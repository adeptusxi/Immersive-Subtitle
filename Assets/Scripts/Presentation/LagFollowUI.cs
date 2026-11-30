using ImmersiveSubtitles.Core;
using UnityEngine;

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

        // hierarchy changes are not allowed during activation, so the parent is synced in LateUpdate
        private void OnEnable()
        {
            following = false;
            if (IsOn)
            {
                worldPosition = anchor.position + YawFrame() * authoredLocalPosition;
                worldRotation = YawFrame() * authoredLocalRotation;
                transform.SetPositionAndRotation(worldPosition, worldRotation);
            }
            else
            {
                transform.SetLocalPositionAndRotation(authoredLocalPosition, authoredLocalRotation);
            }
        }

        private void LateUpdate()
        {
            if (!IsOn)
            {
                // plain head-lock: back under the anchor at the authored local pose
                if (transform.parent != anchor)
                {
                    transform.SetParent(anchor, false);
                }
                transform.SetLocalPositionAndRotation(authoredLocalPosition, authoredLocalRotation);
                worldPosition = transform.position;
                worldRotation = transform.rotation;
                following = false;
                return;
            }

            // world-fixed: detached, so head tracking never drags it along
            if (transform.parent != null)
            {
                transform.SetParent(null, true);
            }

            Transform head = Player.Instance.Head;
            if (!following && LookAwayDegrees(head) > thresholdDegrees)
            {
                following = true;
                snapshotPosition = anchor.position;
                targetOffset = YawFrame() * authoredLocalPosition;
                targetRotation = YawFrame() * authoredLocalRotation;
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

        // the anchor's heading only (no pitch or roll), so the UI stays upright
        private Quaternion YawFrame()
        {
            return Quaternion.Euler(0f, anchor.eulerAngles.y, 0f);
        }

        // angle between player forward and the center of the visible area. 0 while looking straight at it
        private float LookAwayDegrees(Transform head)
        {
            return Vector3.Angle(head.forward, visibleArea.position - head.position);
        }
    }
}
