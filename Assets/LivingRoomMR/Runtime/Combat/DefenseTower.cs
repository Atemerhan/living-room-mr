using UnityEngine;

namespace LivingRoomMR
{
    public sealed class DefenseTower : MonoBehaviour
    {
        [SerializeField] private LayerMask enemyLayers;
        [SerializeField] private Transform muzzle;
        [SerializeField] private VirtualBolt boltPrefab;
        [SerializeField, Min(0.15f)] private float range = 1.6f;
        [SerializeField, Min(0.1f)] private float fireInterval = 0.6f;
        private readonly Collider[] nearby = new Collider[64];
        private float nextShot;

        private Transform projectileRoot;
        public void Configure(Transform origin, VirtualBolt bolt, int targets, Transform owner)
        {
            muzzle = origin;
            boltPrefab = bolt;
            enemyLayers = targets;
            projectileRoot = owner;
        }

        private void OnEnable() => nextShot = Time.time + Random.Range(0f, fireInterval);

        private void Update()
        {
            if (muzzle == null || boltPrefab == null || Time.time < nextShot)
                return;
            nextShot = Time.time + fireInterval;

            VirtualHealth nearest = null;
            float shortest = range * range;
            int count = Physics.OverlapSphereNonAlloc(muzzle.position, range, nearby,
                enemyLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                VirtualHealth candidate = nearby[i].GetComponentInParent<VirtualHealth>();
                if (candidate == null || !candidate.IsAlive)
                    continue;
                float distance = (candidate.AimPoint - muzzle.position).sqrMagnitude;
                if (distance < shortest && distance > 0.000001f)
                {
                    nearest = candidate;
                    shortest = distance;
                }
            }
            if (nearest == null)
                return;
            Vector3 direction = (nearest.AimPoint - muzzle.position).normalized;
            VirtualBolt bolt = Instantiate(boltPrefab, muzzle.position, Quaternion.LookRotation(direction), projectileRoot);
            bolt.Launch(direction, range, enemyLayers);
            bolt.gameObject.SetActive(true);
        }
    }
}
