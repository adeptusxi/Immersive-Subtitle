using ImmersiveSubtitles.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveSubtitles.Presentation
{
    public sealed class SpeechBubbleIndicator : DockedWordIndicator
    {
        [SerializeField] private RectTransform bubble;
        [SerializeField] private Graphic[] outlines;
        [SerializeField] private float tailInset;
        [SerializeField] private float tailBaseWidth;
        [SerializeField] private RectTransform tailOutlinePivot;
        
        protected override RectTransform ArrowOrigin => bubble;

        protected override void BindIcon(SpeakerProfile speaker)
        {
            base.BindIcon(speaker);
            foreach (Graphic outline in outlines)
            {
                if (outline != null)
                {
                    outline.color = speaker.color;
                }
            }
        }

        protected override Vector2 ArrowOffset(Vector2 direction)
        {
            Vector3 scale = bubble.localScale;
            float a = Mathf.Max(0.001f, bubble.rect.width * 0.5f * Mathf.Abs(scale.x) - tailInset);
            float b = Mathf.Max(0.001f, bubble.rect.height * 0.5f * Mathf.Abs(scale.y) - tailInset);
            float aa = a * a;
            float bb = b * b;

            float w = tailBaseWidth * 0.5f * Mathf.Abs(ArrowPivot.localScale.x);
            Vector2 n = new Vector2(-direction.y, direction.x);
            float quadA = direction.x * direction.x / aa + direction.y * direction.y / bb;
            if (quadA <= 0f)
            {
                return Vector2.zero;
            }

            float quadB = Mathf.Abs(w * (direction.x * n.x / aa + direction.y * n.y / bb)); 
            float quadC = w * w * (n.x * n.x / aa + n.y * n.y / bb) - 1f;
            float discriminant = quadB * quadB - quadA * quadC;
            if (discriminant <= 0f)
            {
                return Vector2.zero; 
            }

            float t = (-quadB + Mathf.Sqrt(discriminant)) / quadA;
            return direction * Mathf.Max(0f, t);
        }

        public override void OnPlaced(Transform head, Vector3 target)
        {
            base.OnPlaced(head, target);

            Vector3 scale = ArrowPivot.localScale;
            ArrowPivot.localScale = scale;

            if (tailOutlinePivot != null)
            {
                tailOutlinePivot.localPosition = ArrowPivot.localPosition;
                tailOutlinePivot.localRotation = ArrowPivot.localRotation;
                tailOutlinePivot.localScale = ArrowPivot.localScale;
            }
        }
    }
}
