using ImmersiveSubtitles.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveSubtitles.Presentation
{
    [DefaultExecutionOrder(200)]
    public sealed class LagFollowUI : MonoBehaviour
    {
        [SerializeField] private RectTransform visibleArea;
        [SerializeField] private float thresholdDegrees = 90f;
        [SerializeField] private float followSpeed = 3f;

        private const float ArriveDegrees = 1f;

        private Transform anchor;
        private Vector3 authoredLocalPosition;
        private Quaternion authoredLocalRotation;
        private Vector3 worldPosition;
        private Quaternion worldRotation;
        private bool following;
        
        private Vector3 snapshotPosition;
        private Vector3 targetOffset;
        private Quaternion targetRotation;

        private static bool IsOn => SubtitleRuntime.Preferences.Current.lagFollow;

        private void Awake()
        {
            anchor = transform.parent;
            authoredLocalPosition = transform.localPosition;
            authoredLocalRotation = transform.localRotation;
        }

        private void OnEnable()
        {
            ResetToAuthored();
            RenderPipelineManager.beginCameraRendering += HandleBeginCameraRendering;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= HandleBeginCameraRendering;
        }

        private void LateUpdate()
        {
            if (!IsOn)
            {
                ResetToAuthored();
                return;
            }

            Transform head = Player.Instance.Head;
            if (!following && LookAwayDegrees(head) > thresholdDegrees)
            {
                following = true;
                snapshotPosition = anchor.position;
                targetOffset = anchor.rotation * authoredLocalPosition;
                targetRotation = anchor.rotation * authoredLocalRotation;
            }

            if (following)
            {
                float t = 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);
                Vector3 offset = Vector3.Slerp(worldPosition - snapshotPosition, targetOffset, t);
                worldPosition = snapshotPosition + offset;
                worldRotation = Quaternion.Slerp(worldRotation, targetRotation, t);
                if (Vector3.Angle(offset, targetOffset) < ArriveDegrees)
                {
                    following = false;
                }
            }

            transform.SetPositionAndRotation(worldPosition, worldRotation);
        }

        private void ResetToAuthored()
        {
            transform.SetLocalPositionAndRotation(authoredLocalPosition, authoredLocalRotation);
            worldPosition = transform.position;
            worldRotation = transform.rotation;
            following = false;
        }

        // angle between player forward and the center of the visible area. 0 while looking straight at it
        private float LookAwayDegrees(Transform head)
        {
            return Vector3.Angle(head.forward, visibleArea.position - head.position);
        }

        private void HandleBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (IsOn)
            {
                transform.SetPositionAndRotation(worldPosition, worldRotation);
            }
        }
    }
}
