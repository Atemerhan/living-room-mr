using UnityEngine;

namespace LivingRoomMR
{
    public sealed class EnemyEntry : MonoBehaviour
    {
        [SerializeField] private EnemyWalker enemyPrefab;
        [SerializeField] private Transform baseApproach;
        [SerializeField] private VirtualHealth baseHealth;

        private bool roomReady = true;
        private readonly System.Collections.Generic.List<EnemyWalker> live =
            new System.Collections.Generic.List<EnemyWalker>();

        public void SetRoomReady(bool ready)
        {
            roomReady = ready;
            if (ready) return;
            foreach (var enemy in live)
                if (enemy != null) { enemy.gameObject.SetActive(false); Destroy(enemy.gameObject); }
            live.Clear();
        }

        // Bind to a debug button or call from a wave scheduler.
        public void Spawn()
        {
            if (!roomReady || enemyPrefab == null || baseApproach == null || baseHealth == null)
                return;
            live.RemoveAll(item => item == null);
            EnemyWalker enemy = Instantiate(enemyPrefab, transform.position, transform.rotation);
            live.Add(enemy);
            if (!enemy.TryBegin(transform.position, baseApproach.position, baseHealth))
            {
                Debug.LogWarning("Enemy entry has no complete floor path to the base.", this);
                Destroy(enemy.gameObject);
            }
        }
    }
}
