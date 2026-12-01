using System;
using System.Collections.Generic;
using ImmersiveSubtitles.Core;
using ImmersiveSubtitles.Presentation;
using UnityEngine;

namespace ImmersiveSubtitles.Settings
{
    public sealed class MultipleChoiceUI : MonoBehaviour
    {
        [SerializeField] private ButtonUI[] options;
        [SerializeField] private int[] values;

        public IReadOnlyList<ButtonUI> Options => options;

        private Func<SubtitlePreferences, int> getter;
        private Action<SubtitlePreferences, int> setter;

        public void Bind(Func<SubtitlePreferences, int> get, Action<SubtitlePreferences, int> set)
        {
            getter = get;
            setter = set;

            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                options[i].Clicked += () => Select(index);
            }

            SubtitleRuntime.Preferences.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            SubtitleRuntime.Preferences.Changed -= Refresh;
        }

        private void Select(int index)
        {
            setter(SubtitleRuntime.Preferences.Current, ValueAt(index));
            SubtitleRuntime.Preferences.NotifyChanged();
        }

        private void Refresh()
        {
            int selected = getter(SubtitleRuntime.Preferences.Current);
            for (int i = 0; i < options.Length; i++)
            {
                options[i].SetSelected(ValueAt(i) == selected);
            }
        }

        private int ValueAt(int index)
        {
            return values != null && values.Length == options.Length ? values[index] : index;
        }
    }
}
