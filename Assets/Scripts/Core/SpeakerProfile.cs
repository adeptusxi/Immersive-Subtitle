using UnityEngine;

namespace ImmersiveSubtitles.Core
{
    [CreateAssetMenu(menuName = "Immersive Subtitles/Speaker Profile")]
    public sealed class SpeakerProfile : ScriptableObject
    {
        public string id;
        public string displayName;
        public Color color = Color.white;
        [Tooltip("text colour used instead of color on light backgrounds")] public Color darkColor = Color.black;
        public float speechRate = 1f;
        [Tooltip("null for no audio")] public Voice voice;
        public Sprite icon;

        private const float lightBackgroundLuminance = 0.6f;

        public Color TextColorOn(Color background) => background.grayscale >= lightBackgroundLuminance ? darkColor : color;

        private void OnValidate()
        {
            speechRate = Mathf.Max(0.1f, speechRate);
        }
    }
}
