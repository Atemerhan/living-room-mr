using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace LivingRoomMR
{
    public sealed class DesktopRound : MonoBehaviour
    {
        public static readonly Vector3 Entry = new Vector3(-1.85f, 0f, -0.65f);
        public static readonly Vector3 Base = new Vector3(1.85f, 0f, -0.65f);
        public bool Preparing { get; private set; } = true;
        private Transform buildings, actors;
        private BuildController builder;
        private VirtualHealth health;
        private VirtualBolt boltTemplate;
        private NavMeshData data;
        private NavMeshDataInstance instance;
        private string state = "Prepare";
        private int wave;
        private DesktopRoutes routes;

        public void Configure(BuildController controller, Transform placed)
        {
            builder = controller;
            routes = gameObject.AddComponent<DesktopRoutes>();
            routes.Configure(builder);
            buildings = placed;
            var template = Marker("Bolt template", Vector3.zero, 0.045f, Color.yellow, transform);
            template.SetActive(false);
            boltTemplate = template.AddComponent<VirtualBolt>();
            Marker("Entry", Entry, 0.12f, Color.red, transform);
            ResetRound();
        }

        private static GameObject Marker(string label, Vector3 position, float size, Color color, Transform parent)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            item.name = label;
            item.transform.SetParent(parent);
            item.transform.position = position;
            item.transform.localScale = Vector3.one * size;
            item.GetComponent<Collider>().enabled = false;
            var props = new MaterialPropertyBlock();
            props.SetColor("_Color", color);
            props.SetColor("_BaseColor", color);
            item.GetComponent<Renderer>().SetPropertyBlock(props);
            return item;
        }

        public void ArmTower(GameObject tower)
        {
            routes.Rebuild();
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(tower.transform, false);
            muzzle.localPosition = Vector3.up * 0.38f;
            tower.AddComponent<DefenseTower>().Configure(muzzle, boltTemplate, 1 << 27, actors);
        }

        public bool DrawControls()
        {
            GUI.Label(new Rect(16, 84, 480, 25), $"{state}    Wave {wave}/3    Base {(health != null ? health.Current : 0)}   {routes.Hint}");
            if (Preparing && GUI.Button(new Rect(16, 113, 110, 30), "Start waves"))
            {
                TryStartWaves();
            }
            if (!GUI.Button(new Rect(137, 113, 100, 30), "Restart")) return false;
            ResetRound();
            return true;
        }

        public bool TryStartWaves()
        {
            if (!Preparing || !BakeRoute()) return false;
            Preparing = false;
            builder.CancelPreview();
            StartCoroutine(Waves());
            return true;
        }

        private bool BakeRoute()
        {
            ClearNav();
            Physics.SyncTransforms();
            var sources = new List<NavMeshBuildSource>();
            foreach (var box in transform.GetComponentsInChildren<BoxCollider>())
            {
                int layer = box.gameObject.layer;
                if (!box.enabled || layer < 28 || layer > 30) continue;
                sources.Add(new NavMeshBuildSource {
                    shape = NavMeshBuildSourceShape.Box,
                    transform = box.transform.localToWorldMatrix * Matrix4x4.Translate(box.center),
                    size = box.size, area = layer == 28 ? 0 : 1 });
            }
            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.09f;
            settings.agentHeight = 0.18f;
            settings.agentClimb = 0.03f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.03f;
            data = NavMeshBuilder.BuildNavMeshData(settings, sources,
                new Bounds(Vector3.zero, new Vector3(5, 3, 4)), Vector3.zero, Quaternion.identity);
            if (data != null) instance = NavMesh.AddNavMeshData(data);
            var path = new NavMeshPath();
            if (!instance.valid || !NavMesh.SamplePosition(Entry, out var start, 0.12f, 1))
                state = "Entry off NavMesh";
            else if (!NavMesh.SamplePosition(Base, out var end, 0.12f, 1))
                state = "Base off NavMesh";
            else if (!NavMesh.CalculatePath(start.position, end.position, 1, path) ||
                     path.status != NavMeshPathStatus.PathComplete)
                state = "No complete NavMesh path";
            else return true;
            ClearNav();
            return false;
        }

        private IEnumerator Waves()
        {
            var enemies = new List<EnemyWalker>();
            for (wave = 1; wave <= 3; wave++)
            {
                state = "Defend";
                for (int i = 0; i < wave + 2; i++)
                {
                    var enemy = new GameObject("Enemy");
                    enemy.layer = 27;
                    enemy.transform.SetParent(actors);
                    enemy.transform.position = Entry;
                    var model = Marker("Enemy body", Entry + Vector3.up * 0.09f, 0.18f, Color.red, enemy.transform);
                    model.layer = 27;
                    model.GetComponent<Collider>().enabled = true;
                    enemy.AddComponent<VirtualHealth>().SetAimPoint(model.transform);
                    var agent = enemy.AddComponent<NavMeshAgent>();
                    agent.radius = 0.09f;
                    agent.height = 0.18f;
                    agent.speed = 0.5f;
                    var walker = enemy.AddComponent<EnemyWalker>();
                    if (!walker.TryBegin(Entry, Base, health))
                    {
                        Destroy(enemy);
                        state = "Navigation invalid - restart";
                        yield break;
                    }
                    enemies.Add(walker);
                    yield return new WaitForSeconds(0.9f);
                    if (health == null || !health.IsAlive) { state = "Defeat"; yield break; }
                }
                while (enemies.Count > 0)
                {
                    yield return null;
                    enemies.RemoveAll(e => e == null);
                }
                if (health == null || !health.IsAlive) { state = "Defeat"; yield break; }
            }
            wave = 3;
            state = "Victory";
        }

        public void ResetRound()
        {
            StopAllCoroutines();
            builder.CancelPreview();
            if (actors != null) Retire(actors.gameObject);
            foreach (Transform tower in buildings) Retire(tower.gameObject);
            ClearNav();
            actors = new GameObject("Round actors").transform;
            actors.SetParent(transform);
            health = Marker("Base", Base, 0.25f, Color.cyan, actors).AddComponent<VirtualHealth>();
            wave = 0;
            Physics.SyncTransforms();
            routes.Rebuild();
            state = "Prepare";
            Preparing = true;
        }

        private static void Retire(GameObject item)
        {
            item.SetActive(false);
            Destroy(item);
        }
        private void ClearNav()
        {
            if (instance.valid) instance.Remove();
            if (data != null) Destroy(data);
            data = null;
        }
        private void OnDestroy() => ClearNav();
    }
}
