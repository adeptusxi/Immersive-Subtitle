using System.Collections;
using UnityEngine;

namespace ImmersiveSubtitles.Presentation
{
    public sealed class UIEvents : MonoBehaviour
    {
        [Header("Audio")]
        [SerializeField] private AudioSource click;
        [SerializeField] private AudioSource hover;

        [Header("Haptics")]
        [SerializeField, Range(0f, 1f)] private float hoverHapticAmplitude = 0.2f;
        [SerializeField] private float hoverHapticDuration = 0.03f;
        [SerializeField, Range(0f, 1f)] private float hoverHapticFrequency = 1f;

        private Coroutine hapticCoroutine;

        private void Awake()
        {
            if (click)
            {
                click.playOnAwake = false;
                click.spatialize = false;
                click.spatialBlend = 0f;
            }

            if (hover)
            {
                hover.playOnAwake = false;
                hover.spatialize = false;
                hover.spatialBlend = 0f;
            }
        }

        private void OnEnable()
        {
            ButtonUI.AnyClicked += HandleClick;
            ButtonUI.AnyHovered += HandleHover;
        }

        private void OnDisable()
        {
            ButtonUI.AnyClicked -= HandleClick;
            ButtonUI.AnyHovered -= HandleHover;
            StopHaptic();
        }

        private void HandleClick()
        {
            if (click) click.PlayOneShot(click.clip);
        }

        private void HandleHover()
        {
            if (hover) hover.PlayOneShot(hover.clip);
            StopHaptic();
            hapticCoroutine = StartCoroutine(HoverHaptic());
        }
        
        private IEnumerator HoverHaptic()
        {
            OVRInput.SetControllerVibration(hoverHapticFrequency, hoverHapticAmplitude, OVRInput.Controller.Touch);
            yield return new WaitForSecondsRealtime(hoverHapticDuration);
            OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.Touch);
            hapticCoroutine = null;
        }

        private void StopHaptic()
        {
            if (hapticCoroutine != null)
            {
                StopCoroutine(hapticCoroutine);
                hapticCoroutine = null;
            }
            
            OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.Touch);
        }
    }
}
