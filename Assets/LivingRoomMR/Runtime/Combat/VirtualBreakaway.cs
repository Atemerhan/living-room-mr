using UnityEngine;

namespace LivingRoomMR
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VirtualBreakaway : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float releaseImpulse = 0.35f;
        [SerializeField, Min(0.01f)] private float maxImpulse = 0.7f;
        private Rigidbody body;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
        }

        public void ApplyImpulse(Vector3 impulse, Vector3 point)
        {
            if (body.isKinematic)
            {
                if (impulse.sqrMagnitude < releaseImpulse * releaseImpulse)
                    return;
                body.isKinematic = false;
            }
            body.AddForceAtPosition(Vector3.ClampMagnitude(impulse, maxImpulse), point, ForceMode.Impulse);
        }
    }
}
