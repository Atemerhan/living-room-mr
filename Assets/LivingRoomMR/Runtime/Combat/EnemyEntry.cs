using UnityEngine;

namespace LivingRoomMR
{
    public sealed class EnemyEntry : MonoBehaviour
    {
        [SerializeField] private EnemyWalker enemyPrefab;
        [SerializeField] private Transform baseApproach;
        [SerializeField] private VirtualHealth baseHealth;

        // Bind to a debug button or call from a wave scheduler.
        public void Spawn()
        {
            if (enemyPrefab == null || baseApproach == null || baseHealth == null)
                return;
            EnemyWalker enemy = Instantiate(enemyPrefab, transform.position, transform.rotation);
            if (!enemy.TryBegin(transform.position, baseApproach.position, baseHealth))
            {
                Debug.LogWarning("Enemy entry has no complete floor path to the base.", this);
                Destroy(enemy.gameObject);
            }
        }
    }
}
