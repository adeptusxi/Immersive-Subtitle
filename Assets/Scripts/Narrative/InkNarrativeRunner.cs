using System;
using System.Collections.Generic;
using ImmersiveSubtitles.Core;
using ImmersiveSubtitles.Speech;
using Ink;
using Ink.Runtime;
using UnityEngine;

namespace ImmersiveSubtitles.Narrative
{
    // runs ink story and handles ink<->game interaction 
    public sealed class InkNarrativeRunner
    {
        private const int MaxIterationsPerTick = 500;

        public const string RestartedEventId = "story_restarted"; // raised through GameEvents

        private sealed class Op
        {
            public Action start; // invokved when op reaches front of queue 
            public Func<bool> isDone; // null means it completes instantly 
            public Action cancel; // invoked when Restart drops the op 
            public bool started;
        }

        private readonly Story story;
        private readonly SpeakerRegistry speakers;
        private readonly EmotionCatalog emotions; 
        private readonly string restartKnot; 
        private readonly TurnTracker turnTracker = new();
        private readonly Queue<Op> ops = new();
        private readonly List<ChoiceOption> pendingChoices = new();
        private double now; // time 
        private string lastSpeakerId;

        public RunnerState State { get; private set; } = RunnerState.NotStarted;
        public IReadOnlyList<ChoiceOption> PendingChoices => pendingChoices;
        public event Action<IReadOnlyList<ChoiceOption>> ChoicesPresented;

        public InkNarrativeRunner(Story story, string defaultSpeakerId, SpeakerRegistry speakers, EmotionCatalog emotions = null, string restartKnot = null)
        {
            this.story = story;
            this.speakers = speakers;
            this.emotions = emotions;
            lastSpeakerId = defaultSpeakerId;

            if (!string.IsNullOrEmpty(restartKnot))
            {
                if (story.KnotContainerWithName(restartKnot) != null)
                {
                    this.restartKnot = restartKnot;
                }
                else
                {
                    Debug.LogWarning($"[Subtitles] restart knot '{restartKnot}' not found in the ink story. restart won't work");
                }
            }

            story.allowExternalFunctionFallbacks = false;
            story.onError += (message, type) =>
            {
                if (type == ErrorType.Error)
                {
                    Debug.LogError($"[Subtitles] ink: {message}");
                }
                else
                {
                    Debug.LogWarning($"[Subtitles] ink: {message}");
                }
            };
            
            BindExternals();
        }

        public void Begin()
        {
            State = RunnerState.Running;
        }

        // VAR variables in ink file 
        public void SetVariable(string name, object value)
        {
            story.variablesState[name] = value;
        }
        
        public void Tick(double now)
        {
            if (State == RunnerState.NotStarted)
                return;
            this.now = now;

            for (int i = 0; i < MaxIterationsPerTick; i++)
            {
                if (ops.Count > 0)
                {
                    Op head = ops.Peek();
                    if (!head.started)
                    {
                        head.started = true;
                        head.start?.Invoke();
                    }

                    if (head.isDone != null && !head.isDone())
                    {
                        return;
                    }
                    
                    ops.Dequeue();
                }
                else if (story.canContinue)
                {
                    string text = story.Continue();
                    if (!LineParser.IsBlank(text))
                    {
                        EnqueueLine(text);
                    }
                }
                else if (story.currentChoices.Count > 0)
                {
                    if (State != RunnerState.WaitingForChoice && speakers.AllIdle)
                    {
                        PresentChoices();
                    }
                    
                    return;
                }
                else
                {
                    if (State != RunnerState.Ended)
                    {
                        State = RunnerState.Ended;
                        SubtitleBus.RaiseNarrativeEnded();
                    }
                    
                    return;
                }
            }
            
            Debug.LogWarning($"[Subtitles] ink runner hit max iterations in one tick");
        }

        public void SelectChoice(int index)
        {
            string label = pendingChoices[index].label;
            
            story.ChooseChoiceIndex(index);
            SubtitleBus.RaiseChoiceMade(new ChoiceRecord { index = index, label = label, time = now });
            
            turnTracker.MarkBreak();
            pendingChoices.Clear();
            
            State = RunnerState.Running;
        }

        // drops everything in flight and jumps to the restart knot 
        public void Restart()
        {
            if (restartKnot == null)
            {
                Debug.LogWarning("[Subtitles] restart ignored: no valid restart knot");
                return;
            }

            foreach (Op op in ops)
            {
                op.cancel?.Invoke();
            }
            ops.Clear();

            pendingChoices.Clear();
            turnTracker.MarkBreak();
            speakers.StopAll();

            story.ChoosePathString(restartKnot);
            if (State != RunnerState.NotStarted)
            {
                State = RunnerState.Running;
            }
        }

        private void EnqueueLine(string text)
        {
            ParsedLine line = LineParser.Parse(text, story.currentTags, emotions);
            foreach (string warning in line.warnings) // bad parse 
            {
                Debug.LogWarning($"[Subtitles] {warning} in \"{line.displayText}\""); 
            }

            string speakerId = line.speakerId ?? lastSpeakerId;
            lastSpeakerId = speakerId;
            TurnAssignment turn = turnTracker.Assign(speakerId, line.newTurn);

            if (!speakers.TryGet(speakerId, out SpeakerQueue queue))
            {
                Debug.LogError($"[Subtitles] skipping unknown speaker '{speakerId}': \"{line.displayText}\"");
                return;
            }
            
            SegmentRequest request = new()
            {
                displayText = line.displayText,
                countedText = line.countedText,
                turnId = turn.turnId,
                indexInTurn = turn.indexInTurn,
                rate = queue.Profile.speechRate,
                delaySeconds = line.delaySeconds ?? 0,
                volume = line.volume,
                textSize = line.textSize,
                lingerSeconds = line.lingerSeconds,
            };
            
            SegmentPlayback playback = null;
            
            ops.Enqueue(new Op
            {
                start = () => playback = queue.Enqueue(request),
                isDone = line.isAsync ? null : () => playback.IsDone,
            });
        }

        private void PresentChoices()
        {
            pendingChoices.Clear();
            List<Choice> choices = story.currentChoices;
            
            for (int i = 0; i < choices.Count; i++)
            {
                pendingChoices.Add(new ChoiceOption { index = i, label = choices[i].text });
            }
            
            State = RunnerState.WaitingForChoice;

            if (IsAtRestartKnot(choices))
            {
                SubtitleBus.RaiseNarrativeRestarted();
                GameEvents.Raise(RestartedEventId);
            }

            ChoicesPresented?.Invoke(pendingChoices);
        }

        private bool IsAtRestartKnot(List<Choice> choices)
        {
            if (restartKnot == null)
            {
                return false;
            }

            foreach (Choice choice in choices)
            {
                string path = choice.sourcePath;
                if (path != null && (path == restartKnot || path.StartsWith(restartKnot + ".")))
                {
                    return true;
                }
            }

            return false;
        }

        // EXTERNAL funcs in ink file. enqueues an Op and breaks the turn 
        private void BindExternals()
        {
            story.BindExternalFunction("wait_for", (string eventId) => EnqueueWaitFor(eventId), false);
            story.BindExternalFunction("wait_seconds", (float seconds) =>
            {
                double endAt = 0;
                EnqueueAction(() => endAt = now + seconds, () => now >= endAt);
            }, false);
            story.BindExternalFunction("wait_all", () => EnqueueAction(null, () => speakers.AllIdle), false);
            story.BindExternalFunction("event", (string eventId) => EnqueueAction(() => GameEvents.Raise(eventId), null), false);
        }
        
        private void EnqueueWaitFor(string eventId)
        {
            bool raised = false;
            void HandleRaised(string id)
            {
                if (id != eventId)
                {
                    return;
                }
                
                raised = true;
                GameEvents.Raised -= HandleRaised;
            }
            EnqueueAction(() => GameEvents.Raised += HandleRaised, () => raised, () => GameEvents.Raised -= HandleRaised);
        }

        private void EnqueueAction(Action start, Func<bool> isDone, Action cancel = null)
        {
            ops.Enqueue(new Op { start = start, isDone = isDone, cancel = cancel });
            turnTracker.MarkBreak();
        }
    }
    
    public static class GameEvents
    {
        public static event Action<string> Raised;

        public static void Raise(string eventId)
        {
            Debug.Log($"[Subtitles] event {eventId}");
            Raised?.Invoke(eventId);
        }
    }
}
