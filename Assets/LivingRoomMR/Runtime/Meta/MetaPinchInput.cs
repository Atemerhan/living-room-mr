#if LIVING_ROOM_META
using UnityEngine;

namespace LivingRoomMR
{
    public sealed class MetaPinchInput : MonoBehaviour
    {
        [SerializeField] private OVRHand pointingHand;
        [SerializeField] private OVRHand rotationHand;
        [SerializeField] private BuildController builder;
        [SerializeField] private MetaRoomAdapter room;
        private bool rotationWasHeld = true;

        private void Update()
        {
            if (builder == null || !builder.isActiveAndEnabled)
                return;
            if ((room != null && !room.IsReady) || !IsReliable(pointingHand) ||
                !pointingHand.IsPointerPoseValid || pointingHand.PointerPose == null)
            {
                builder.CancelPreview();
                rotationWasHeld = true;
                return;
            }

            bool held = pointingHand.GetFingerIsPinching(OVRHand.HandFinger.Index);
            if (IsReliable(rotationHand))
            {
                bool rotate = rotationHand.GetFingerIsPinching(OVRHand.HandFinger.Index);
                if (held && rotate && !rotationWasHeld)
                    builder.RotateClockwise();
                rotationWasHeld = rotate;
            }
            else
                rotationWasHeld = true;

            Transform pointer = pointingHand.PointerPose;
            builder.BeginFrame(new Ray(pointer.position, pointer.forward), true, held);
        }

        private static bool IsReliable(OVRHand hand) =>
            hand != null && hand.IsTracked && !hand.IsSystemGestureInProgress &&
            hand.GetFingerConfidence(OVRHand.HandFinger.Index) == OVRHand.TrackingConfidence.High;

        private void OnDisable()
        {
            rotationWasHeld = true;
            if (builder != null)
                builder.CancelPreview();
        }
    }
}
#endif
