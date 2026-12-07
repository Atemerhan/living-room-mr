using UnityEngine;
using UnityEngine.AI;

namespace LivingRoomMR
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class EnemyWalker : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float sampleRadius = 0.25f;
        [SerializeField, Min(0.01f)] private float heightTolerance = 0.15f;
        [SerializeField, Min(0.05f)] private float arrivalDistance = 0.2f;
        [SerializeField, Min(1f)] private float blockedTimeout = 3f;
        [SerializeField, Min(0f)] private float baseDamage = 1f;
        private NavMeshAgent agent;
        private NavMeshPath path;
        private VirtualHealth goal;
        private Vector3 destination;
        private float blockedSince = -1f;
        private float nextRetry;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            path = new NavMeshPath();
        }

        // Call once on a newly spawned enemy. The entry and goal marker sit on the floor.
        public bool TryBegin(Vector3 entry, Vector3 goalMarker, VirtualHealth target)
        {
            if (target == null || !target.IsAlive)
                return false;
            var filter = new NavMeshQueryFilter
            {
                agentTypeID = agent.agentTypeID,
                areaMask = agent.areaMask
            };
            if (!TrySample(entry, filter, out Vector3 start) ||
                !TrySample(goalMarker, filter, out destination) ||
                !NavMesh.CalculatePath(start, destination, filter, path) ||
                path.status != NavMeshPathStatus.PathComplete ||
                !agent.Warp(start) || !agent.SetPath(path))
                return false;

            goal = target;
            agent.stoppingDistance = arrivalDistance * 0.75f;
            return true;
        }

        private bool TrySample(Vector3 marker, NavMeshQueryFilter filter, out Vector3 position)
        {
            position = default;
            if (!NavMesh.SamplePosition(marker, out NavMeshHit hit, sampleRadius, filter) ||
                Mathf.Abs(marker.y - hit.position.y) > heightTolerance)
                return false;
            position = hit.position;
            return true;
        }

        private void Update()
        {
            if (goal == null || !goal.IsAlive)
            {
                Destroy(gameObject);
                return;
            }
            if (agent.isOnNavMesh && !agent.pathPending &&
                (destination - agent.nextPosition).sqrMagnitude <= arrivalDistance * arrivalDistance)
            {
                VirtualHealth target = goal;
                goal = null;
                target.Damage(baseDamage);
                Destroy(gameObject);
                return;
            }
            if (agent.isOnNavMesh && (agent.pathPending ||
                (agent.hasPath && !agent.isPathStale && agent.pathStatus == NavMeshPathStatus.PathComplete)))
            {
                blockedSince = -1f;
                return;
            }

            if (blockedSince < 0f)
                blockedSince = Time.time;
            if (Time.time - blockedSince >= blockedTimeout)
            {
                Destroy(gameObject);
                return;
            }
            if (Time.time >= nextRetry && agent.isOnNavMesh)
            {
                nextRetry = Time.time + 0.5f;
                if (agent.CalculatePath(destination, path) && path.status == NavMeshPathStatus.PathComplete)
                    agent.SetPath(path);
                else if (agent.hasPath)
                    agent.ResetPath();
            }
        }
    }
}
