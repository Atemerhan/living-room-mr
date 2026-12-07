using System;
using UnityEngine;

namespace LivingRoomMR
{
    public sealed class VirtualHealth : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maxHealth = 10f;
        [SerializeField] private bool destroyOnDeath = true;
        [SerializeField] private Transform aimPoint;
        public float Current { get; private set; }
        public bool IsAlive => Current > 0f;
        public Vector3 AimPoint => aimPoint != null ? aimPoint.position : transform.position;
        public event Action Died;

        public void SetAimPoint(Transform point) => aimPoint = point;

        private void Awake() => Current = maxHealth;

        public void Damage(float amount)
        {
            if (!IsAlive || amount <= 0f)
                return;
            Current = Mathf.Max(0f, Current - amount);
            if (IsAlive)
                return;
            Died?.Invoke();
            if (destroyOnDeath)
                Destroy(gameObject);
        }
    }
}
