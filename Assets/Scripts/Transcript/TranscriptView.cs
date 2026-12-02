using ImmersiveSubtitles.Core;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveSubtitles.Transcript
{
    // populates the transcript UI 
    [DefaultExecutionOrder(200)]
    public sealed class TranscriptView : MonoBehaviour
    {
        private const float BottomThreshold = 1f; // canvas units
        private static readonly Regex EmotionStyling = new(@"</?(font|color)\b[^>]*>", RegexOptions.Compiled);

        [SerializeField] private GameObject canvasRoot;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private TMP_Text text;
        [SerializeField, Tooltip("panel background, for picking speaker name colours")] private Graphic background;

        private readonly StringBuilder builder = new();
        private TranscriptLog log;
        private bool pinnedToBottom = true;
        private float lastContentHeight;

        private void Awake()
        {
            log = new TranscriptLog();
            log.EntryAdded += _ => RebuildText();
            log.EntryUpdated += _ => RebuildText();
            log.InitSubscriptions();
            SubtitleBus.NarrativeRestarted += Clear;
            
            RebuildText();
        }

        private void OnDestroy()
        {
            log.CleanupSubscriptions();
            SubtitleBus.NarrativeRestarted -= Clear;
        }

        private void LateUpdate()
        {
            if (canvasRoot.activeSelf)
            {
                UpdateAutoScroll();
            }
        }

        public void Clear()
        {
            log.Clear();
            RebuildText();
            pinnedToBottom = true;
        }

        private void Toggle()
        {
            if (canvasRoot.activeSelf)
            {
                canvasRoot.SetActive(false);
                return;
            }

            canvasRoot.SetActive(true);
            pinnedToBottom = true;
            lastContentHeight = -1f; 
        }

        private void UpdateAutoScroll()
        {
            RectTransform content = scrollRect.content;
            float contentHeight = content.rect.height;
            float maxScroll = contentHeight - scrollRect.viewport.rect.height;
            
            if (contentHeight == lastContentHeight)
            {
                pinnedToBottom = maxScroll - content.anchoredPosition.y <= BottomThreshold;
                return;
            }

            lastContentHeight = contentHeight;
            if (pinnedToBottom)
            {
                content.anchoredPosition = new Vector2(content.anchoredPosition.x, Mathf.Max(0f, maxScroll));
                scrollRect.velocity = Vector2.zero;
            }
        }
        
        private void RebuildText()
        {
            builder.Clear();
            foreach (TranscriptEntry entry in log.Entries)
            {
                if (builder.Length > 0)
                {
                    builder.Append("\n\n");
                }

                Append(entry);
            }

            text.text = builder.ToString();
        }

        private void Append(TranscriptEntry entry)
        {
            if (entry.type == TranscriptEntryType.Choice)
            {
                builder.Append("› ").Append(entry.Paragraph);
                return;
            }

            builder.Append("<color=#")
                .Append(ColorUtility.ToHtmlStringRGB(entry.speaker.TextColorOn(background.color)))
                .Append('>')
                .Append(entry.speaker.displayName)
                .Append("</color>\n")
                .Append(EmotionStyling.Replace(entry.Paragraph, string.Empty));
            
            if (entry.interrupted)
            {
                builder.Append(" —");
            }
        }
    }
}
