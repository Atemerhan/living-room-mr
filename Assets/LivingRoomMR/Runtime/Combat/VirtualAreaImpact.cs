using System.Collections.Generic;
using UnityEngine;

namespace LivingRoomMR
{
    public sealed class VirtualAreaImpact : MonoBehaviour
    {
        [SerializeField] private LayerMask moveableLayers;
        [SerializeField, Min(0.05f)] private float radius = 0.4f;
        [SerializeField, Min(0f)] private float damage = 2f;
        [SerializeField, Min(0f)] private float impulse = 0.55f;
        private readonly Collider[] contacts = new Collider[64];
        private readonly HashSet<VirtualHealth> damaged = new HashSet<VirtualHealth>();
        private readonly HashSet<VirtualBreakaway> moved = new HashSet<VirtualBreakaway>();

        public void Apply(Vector3 origin, LayerMask enemyLayers)
        {
            damaged.Clear();
            moved.Clear();
            int count = Physics.OverlapSphereNonAlloc(origin, radius, contacts,
                moveableLayers.value | enemyLayers.value, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider contact = contacts[i];
                int layer = 1 << contact.gameObject.layer;
                if ((layer & enemyLayers.value) != 0)
                {
                    VirtualHealth health = contact.GetComponentInParent<VirtualHealth>();
                    if (health != null && damaged.Add(health))
                        health.Damage(damage);
                }
                if ((layer & moveableLayers.value) != 0)
                {
                    VirtualBreakaway item = contact.GetComponentInParent<VirtualBreakaway>();
                    if (item == null || !moved.Add(item))
                        continue;
                    Vector3 delta = item.transform.position - origin;
                    float attenuation = Mathf.Clamp01(1f - delta.magnitude / radius);
                    Vector3 away = delta.sqrMagnitude > 0.000001f ? delta.normalized : Vector3.up;
                    item.ApplyImpulse(away * impulse * attenuation, contact.ClosestPoint(origin));
                }
            }
        }
    }
}
