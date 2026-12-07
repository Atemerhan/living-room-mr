using System;
using UnityEngine;

namespace LivingRoomMR
{
    public sealed class BuildController : MonoBehaviour
    {
        [SerializeField] private BuildDefinition selected;
        [SerializeField] private Transform buildingsRoot;
        [SerializeField] private LayerMask rayMask;
        [SerializeField] private LayerMask occupancyMask;
        [SerializeField, Range(0, 31)] private int buildingLayer;
        [SerializeField, Min(0f)] private float snapStep = 0.05f;
        [SerializeField, Min(0f)] private float edgeMargin = 0.012f;
        [SerializeField, Min(0.1f)] private float rayDistance = 6f;
        [SerializeField] private Color validColor = new Color(0.1f, 0.8f, 0.55f);
        [SerializeField] private Color invalidColor = new Color(0.92f, 0.25f, 0.18f);

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private GameObject ghost;
        private Renderer[] ghostRenderers;
        private MaterialPropertyBlock tint;
        private bool wasHeld;
        private bool blockedUntilRelease;
        private bool uiCaptured;
        private bool focused = true;
        private int quarterTurns;
        private bool roomReady = true;
        public string Status { get; private set; } = "Ready";
        public Func<Pose, Vector3, BuildSurface, string> RouteRule;
        private readonly System.Collections.Generic.List<PlacedBuilding> buildings =
            new System.Collections.Generic.List<PlacedBuilding>();

        public void SetRoomReady(bool ready)
        {
            CancelPreview();
            roomReady = ready;
            if (!ready) { Status = "Room updating"; return; }
            Physics.SyncTransforms();
            buildings.RemoveAll(item => item == null);
            foreach (var item in buildings)
            {
                Pose pose = new Pose(item.transform.position, item.transform.rotation);
                var up = pose.rotation * Vector3.up;
                string reason = "Support missing";
                if (Physics.Raycast(pose.position + up * 0.04f, -up, out var hit, 0.08f,
                    rayMask.value & ~(1 << buildingLayer), QueryTriggerInteraction.Ignore))
                {
                    var support = hit.collider.GetComponentInParent<BuildSurface>();
                    if (support != null && support.SurfaceKind == item.Kind &&
                        Mathf.Abs(Vector3.Dot(hit.point - pose.position, up)) < 0.012f &&
                        Vector3.Dot(hit.normal, up) > 0.98f)
                        reason = Validate(pose, support, item.Definition, item.transform);
                }
                item.RepositionReason = reason;
                item.gameObject.SetActive(reason == null);
                Physics.SyncTransforms();
            }
        }

        public event Action<BuildDefinition, GameObject, BuildSurface> Placed;

        public void Configure(BuildDefinition definition, LayerMask aiming, LayerMask occupancy,
            int placedLayer, Transform root)
        {
            Select(definition);
            rayMask = aiming;
            occupancyMask = occupancy;
            buildingLayer = placedLayer;
            buildingsRoot = root;
        }

        public void Select(BuildDefinition definition)
        {
            CancelPreview();
            selected = definition;
            quarterTurns = 0;
            if (ghost != null)
                Destroy(ghost);
            ghost = null;
        }

        public void RotateClockwise() => quarterTurns = (quarterTurns + 1) % 4;

        public void SetUiCaptured(bool captured)
        {
            uiCaptured = captured;
            if (captured)
                CancelPreview();
        }

        public event Action HideCandidate;

        public void CancelPreview()
        {
            HideCandidate?.Invoke();
            wasHeld = false;
            blockedUntilRelease = true;
            if (ghost != null)
                ghost.SetActive(false);
        }

        public void BeginFrame(Ray ray, bool validInput, bool held)
        {
            if (!validInput || uiCaptured || !focused || !roomReady)
            {
                CancelPreview();
                return;
            }
            if (blockedUntilRelease)
            {
                if (!held)
                    blockedUntilRelease = false;
                return;
            }
            if (held)
            {
                UpdatePreview(ray);
            }
            else if (wasHeld)
            {
                if (ghost != null)
                    ghost.SetActive(false);
                Physics.SyncTransforms();
                if (TryPose(ray, out Pose pose, out BuildSurface support) &&
                    CheckCandidate(pose, support) == null)
                {
                    GameObject placed = Instantiate(selected.prefab, pose.position, pose.rotation, buildingsRoot);
                    SetColliderLayers(placed, buildingLayer);
                    placed.SetActive(true);
                    Physics.SyncTransforms();
                    var record = placed.AddComponent<PlacedBuilding>();
                    record.Definition = selected;
                    record.Kind = support.SurfaceKind;
                    buildings.Add(record);
                    Status = "Placed";
                    Placed?.Invoke(selected, placed, support);
                }
            }
            if (!held) HideCandidate?.Invoke();
            wasHeld = held;
        }

        private bool TryPose(Ray ray, out Pose pose, out BuildSurface support)
        {
            Status = "No supporting surface";
            pose = default;
            support = null;
            if (selected == null || selected.prefab == null ||
                selected.size.x <= 0f || selected.size.y <= 0.01f || selected.size.z <= 0f ||
                !Physics.Raycast(ray, out RaycastHit hit, rayDistance, rayMask, QueryTriggerInteraction.Ignore))
                return false;

            support = hit.collider.GetComponentInParent<BuildSurface>();
            if (support == null)
                Status = hit.collider.gameObject.layer == buildingLayer ? "Building occupied" : "Furniture occupied";
            if (support == null || !support.isActiveAndEnabled ||
                Vector3.Dot(hit.normal, support.transform.up) < 0.95f)
                return false;

            pose = new Pose(support.Snap(hit.point, snapStep),
                support.transform.rotation * Quaternion.Euler(0f, 90f * quarterTurns, 0f));
            return true;
        }

        private string Validate(Pose pose, BuildSurface support, BuildDefinition definition, Transform ignore = null)
        {
            if ((definition.allowedSurfaces & support.SurfaceKind) == 0)
                return "Surface type unavailable";
            Vector3 half = definition.size * 0.5f;
            if (!support.ContainsFootprint(pose, new Vector2(half.x + edgeMargin, half.z + edgeMargin)))
                return "Footprint outside support";

            const float clearance = 0.006f;
            Vector3 center = pose.position + pose.rotation * Vector3.up *
                (half.y + clearance * 0.5f);
            half.y -= clearance * 0.5f;
            if (Physics.CheckBox(center, half, pose.rotation, occupancyMask.value & ~(1 << buildingLayer),
                QueryTriggerInteraction.Ignore)) return "Furniture occupied";
            if (ignore == null)
                return Physics.CheckBox(center, half, pose.rotation, occupancyMask.value & (1 << buildingLayer),
                    QueryTriggerInteraction.Ignore) ? "Building occupied" : null;
            foreach (var hit in Physics.OverlapBox(center, half, pose.rotation, 1 << buildingLayer,
                QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(ignore)) return "Building occupied";
            return null;
        }

        private string CheckCandidate(Pose pose, BuildSurface support)
        {
            Status = Validate(pose, support, selected);
            if (Status != null) HideCandidate?.Invoke();
            else Status = RouteRule?.Invoke(pose, selected.size, support);
            return Status;
        }

        private void UpdatePreview(Ray ray)
        {
            if (!TryPose(ray, out Pose pose, out BuildSurface support))
            {
                HideCandidate?.Invoke();
                if (ghost != null)
                    ghost.SetActive(false);
                return;
            }

            if (ghost == null)
            {
                if (selected.previewPrefab != null)
                {
                    ghost = Instantiate(selected.previewPrefab);
                }
                else
                {
                    ghost = new GameObject("Build preview");
                    GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    visual.transform.SetParent(ghost.transform, false);
                    visual.transform.localScale = selected.size;
                    visual.transform.localPosition = Vector3.up * selected.size.y * 0.5f;
                }
                foreach (Collider item in ghost.GetComponentsInChildren<Collider>(true))
                    item.enabled = false;
                ghostRenderers = ghost.GetComponentsInChildren<Renderer>(true);
                tint = new MaterialPropertyBlock();
            }

            ghost.transform.SetPositionAndRotation(pose.position, pose.rotation);
            ghost.SetActive(true);
            Color color = CheckCandidate(pose, support) == null ? validColor : invalidColor;
            Status ??= "Ready to place";
            foreach (Renderer item in ghostRenderers)
            {
                item.GetPropertyBlock(tint);
                tint.SetColor(BaseColor, color);
                tint.SetColor(ColorId, color);
                item.SetPropertyBlock(tint);
            }
        }

        private static void SetColliderLayers(GameObject placed, int layer)
        {
            foreach (Collider item in placed.GetComponentsInChildren<Collider>(true))
                item.gameObject.layer = layer;
        }

        private void OnDisable() => CancelPreview();

        private void OnApplicationFocus(bool hasFocus)
        {
            focused = hasFocus;
            if (!hasFocus)
                CancelPreview();
        }

        private void OnDestroy()
        {
            if (ghost != null)
                Destroy(ghost);
        }
    }
}
