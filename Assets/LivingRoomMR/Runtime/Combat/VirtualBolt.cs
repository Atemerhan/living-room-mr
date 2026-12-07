using UnityEngine;

namespace LivingRoomMR
{
    public sealed class VirtualBolt : MonoBehaviour
    {
        [SerializeField] private LayerMask blockers;
        [SerializeField, Min(0.002f)] private float radius = 0.012f;
        [SerializeField, Min(0.1f)] private float speed = 3f;
        [SerializeField, Min(0f)] private float damage = 2f;
        [SerializeField, Min(0f)] private float impulse = 0.15f;
        [SerializeField] private VirtualAreaImpact areaImpact;
        private Vector3 direction;
        private float remaining;
        private LayerMask enemies;
        private bool active;

        public void Launch(Vector3 launchDirection, float distance, LayerMask enemyMask)
        {
            direction = launchDirection.normalized;
            remaining = distance;
            enemies = enemyMask;
            active = true;
        }

        private void FixedUpdate()
        {
            if (!active)
                return;
            float step = Mathf.Min(remaining, speed * Time.fixedDeltaTime);
            if (Physics.SphereCast(transform.position, radius, direction, out RaycastHit hit,
                step, blockers.value | enemies.value, QueryTriggerInteraction.Ignore))
            {
                if (areaImpact != null)
                    areaImpact.Apply(hit.point, enemies);
                else
                {
                    if ((enemies.value & (1 << hit.collider.gameObject.layer)) != 0)
                        hit.collider.GetComponentInParent<VirtualHealth>()?.Damage(damage);
                    hit.collider.GetComponentInParent<VirtualBreakaway>()?.ApplyImpulse(direction * impulse, hit.point);
                }
                Destroy(gameObject);
                active = false;
                return;
            }
            transform.position += direction * step;
            remaining -= step;
            if (remaining <= 0f)
                Destroy(gameObject);
        }
    }
}
