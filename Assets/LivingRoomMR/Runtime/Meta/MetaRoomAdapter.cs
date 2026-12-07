#if LIVING_ROOM_META
using System.Collections.Generic;
using Meta.XR.MRUtilityKit;
using UnityEngine;
using UnityEngine.Events;
#if LIVING_ROOM_NAV
using Unity.AI.Navigation;
#endif

namespace LivingRoomMR
{
    public sealed class MetaRoomAdapter : MonoBehaviour
    {
        [SerializeField] private MRUK mruk;
        [SerializeField] private BuildController builder;
        [SerializeField, Range(0, 31)] private int floorLayer;
        [SerializeField, Range(0, 31)] private int obstacleLayer;
        [SerializeField] private UnityEvent roomInvalidated;
        [SerializeField] private UnityEvent roomReady;
        [SerializeField] private UnityEvent roomUnavailable;

        private readonly List<Mesh> ownedMeshes = new List<Mesh>();
        private GameObject proxyRoot;
        [SerializeField] private EnemyEntry[] entries = new EnemyEntry[0];
#if LIVING_ROOM_NAV
        [SerializeField] private NavMeshSurface navigation;
#endif
        private bool rebuildRequested;
        public bool IsReady { get; private set; }

        private void OnEnable()
        {
            Clear();
            if (mruk == null)
                return;
            mruk.SceneLoadedEvent.AddListener(RequestRebuild);
            mruk.RoomCreatedEvent.AddListener(OnRoomChanged);
            mruk.RoomUpdatedEvent.AddListener(OnRoomChanged);
            mruk.RoomRemovedEvent.AddListener(OnRoomChanged);
            if (mruk.IsInitialized)
                RequestRebuild();
        }

        private void OnDisable()
        {
            if (mruk != null)
            {
                mruk.SceneLoadedEvent.RemoveListener(RequestRebuild);
                mruk.RoomCreatedEvent.RemoveListener(OnRoomChanged);
                mruk.RoomUpdatedEvent.RemoveListener(OnRoomChanged);
                mruk.RoomRemovedEvent.RemoveListener(OnRoomChanged);
            }
            rebuildRequested = false;
            Clear();
        }

        public void RequestRebuild()
        {
            if (isActiveAndEnabled)
                { Clear(); rebuildRequested = true; }
        }
        private void OnRoomChanged(MRUKRoom room) => RequestRebuild();

        private void LateUpdate()
        {
            if (!rebuildRequested)
                return;
            rebuildRequested = false;
            try { Rebuild(); }
            catch (System.Exception error) { Clear(); roomUnavailable?.Invoke(); Debug.LogException(error, this); }
        }

        private void Rebuild()
        {
            Clear();
            MRUKRoom room = mruk != null ? mruk.GetCurrentRoom() : null;
            if (room == null)
            {
                roomUnavailable?.Invoke();
                return;
            }

            proxyRoot = new GameObject("Room collision proxies");
            proxyRoot.SetActive(false);
            bool hasFloor = false;
            foreach (MRUKAnchor anchor in room.Anchors)
            {
                if (anchor.HasAnyLabel(MRUKAnchor.SceneLabels.FLOOR))
                    hasFloor |= CreatePlane(anchor, BuildSurface.Kind.Floor, floorLayer);
                else if (anchor.HasAnyLabel(MRUKAnchor.SceneLabels.TABLE))
                {
                    if (anchor.VolumeBounds.HasValue)
                        CreateVolume(anchor, true);
                    else
                        CreatePlane(anchor, BuildSurface.Kind.Table, obstacleLayer);
                }
                else if (anchor.VolumeBounds.HasValue &&
                         !anchor.HasAnyLabel(MRUKAnchor.SceneLabels.DOOR_FRAME | MRUKAnchor.SceneLabels.WINDOW_FRAME))
                    CreateVolume(anchor, false);
                else if (anchor.HasAnyLabel(MRUKAnchor.SceneLabels.WALL_FACE) &&
                         anchor.PlaneRect is Rect wall)
                {
                    GameObject item = CreateProxy(anchor.name, obstacleLayer, anchor.transform.position,
                        anchor.transform.rotation);
                    BoxCollider box = item.AddComponent<BoxCollider>();
                    box.center = new Vector3(wall.center.x, wall.center.y, -0.015f);
                    box.size = new Vector3(wall.width, wall.height, 0.03f);
                }
            }

            if (!hasFloor)
            {
                Clear();
                roomUnavailable?.Invoke();
                return;
            }
            proxyRoot.SetActive(true);
            Physics.SyncTransforms();
            builder?.SetRoomReady(true);
#if LIVING_ROOM_NAV
            if (navigation != null) navigation.BuildNavMesh();
#endif
            IsReady = true;
            roomReady?.Invoke();
            foreach (var entry in entries) if (entry != null) entry.SetRoomReady(true);
        }

        private bool CreatePlane(MRUKAnchor anchor, BuildSurface.Kind kind, int layer)
        {
            if (Vector3.Dot(anchor.transform.forward, Vector3.up) < 0.95f)
                return false;

            Vector2[] outline;
            var boundary = anchor.PlaneBoundary2D;
            if (boundary != null && boundary.Count >= 3)
            {
                outline = new Vector2[boundary.Count];
                for (int i = 0; i < outline.Length; i++)
                    outline[i] = new Vector2(boundary[i].x, -boundary[i].y);
            }
            else if (kind == BuildSurface.Kind.Table && anchor.PlaneRect is Rect rect)
            {
                outline = BuildSurface.Rectangle(rect.width, rect.height);
                for (int i = 0; i < outline.Length; i++)
                    outline[i] += new Vector2(rect.center.x, -rect.center.y);
            }
            else
                return false;

            Mesh mesh = RoomPolygonMesh.Create(outline, anchor.name);
            if (mesh == null)
                return false;
            ownedMeshes.Add(mesh);
            GameObject item = CreateProxy(anchor.name, layer, anchor.transform.position,
                HorizontalFrame(anchor.transform));
            item.AddComponent<MeshCollider>().sharedMesh = mesh;
            item.AddComponent<BuildSurface>().Configure(kind, outline);
            return true;
        }

        private void CreateVolume(MRUKAnchor anchor, bool buildable)
        {
            Bounds bounds = anchor.VolumeBounds.Value;
            Vector3 size = new Vector3(bounds.size.x, bounds.size.z, bounds.size.y);
            if (size.x <= 0f || size.y <= 0f || size.z <= 0f)
                return;
            Vector3 top = anchor.transform.TransformPoint(bounds.center.x, bounds.center.y, bounds.max.z);
            GameObject item = CreateProxy(anchor.name, obstacleLayer, top, HorizontalFrame(anchor.transform));
            BoxCollider box = item.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -size.y * 0.5f, 0f);
            box.size = size;
            if (buildable && Vector3.Dot(item.transform.up, Vector3.up) >= 0.95f)
                item.AddComponent<BuildSurface>().Configure(BuildSurface.Kind.Table,
                    BuildSurface.Rectangle(size.x, size.z));
        }

        private static Quaternion HorizontalFrame(Transform anchor) =>
            Quaternion.LookRotation(-anchor.up, anchor.forward);

        private GameObject CreateProxy(string objectName, int layer, Vector3 position, Quaternion rotation)
        {
            var item = new GameObject(objectName) { layer = layer };
            item.transform.SetParent(proxyRoot.transform, false);
            item.transform.SetPositionAndRotation(position, rotation);
#if LIVING_ROOM_NAV
            if (layer == obstacleLayer)
            {
                NavMeshModifier modifier = item.AddComponent<NavMeshModifier>();
                modifier.overrideArea = true;
                modifier.area = UnityEngine.AI.NavMesh.GetAreaFromName("Not Walkable");
            }
#endif
            return item;
        }

        private void Clear()
        {
            foreach (var entry in entries) if (entry != null) entry.SetRoomReady(false);
#if LIVING_ROOM_NAV
            if (navigation != null) navigation.RemoveData();
#endif
            bool wasReady = IsReady;
            IsReady = false;
            if (builder != null)
                builder.SetRoomReady(false);
            if (wasReady)
                roomInvalidated?.Invoke();
            if (proxyRoot != null)
            {
                proxyRoot.SetActive(false);
                Destroy(proxyRoot);
                proxyRoot = null;
            }
            foreach (Mesh mesh in ownedMeshes)
                Destroy(mesh);
            ownedMeshes.Clear();
        }
    }
}
#endif
