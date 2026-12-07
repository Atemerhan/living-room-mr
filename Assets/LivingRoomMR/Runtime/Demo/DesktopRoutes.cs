using System.Linq;
using UnityEngine;

namespace LivingRoomMR
{
    public sealed class DesktopRoutes : MonoBehaviour
    {
        private const int Width = 44, Height = 36;
        private const float Cell = 0.1f, Radius = 0.09f;
        private readonly bool[] blocked = new bool[Width * Height];
        private int[] current;
        private RectInt? previous;
        private int previousRotation;
        private string rejection;
        private LineRenderer currentLine, candidateLine;
        private Material material;
        private int start, goal;
        public string Hint { get; private set; }

        public void Configure(BuildController builder)
        {
            start = Index(DesktopRound.Entry);
            goal = Index(DesktopRound.Base);
            material = new Material(Shader.Find("Sprites/Default"));
            currentLine = Line("Current route", Color.cyan, 0.025f);
            candidateLine = Line("Proposed route", Color.yellow, 0.013f);
            builder.RouteRule = Preview;
            builder.HideCandidate += Hide;
            Rebuild();
        }

        private LineRenderer Line(string label, Color color, float width)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(transform);
            var line = obj.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.startColor = line.endColor = color;
            line.widthMultiplier = width;
            line.positionCount = 0;
            return line;
        }

        private static Vector3 Point(int index) =>
            new Vector3((index % Width + 0.5f - Width / 2) * Cell, 0.018f,
                        (index / Width + 0.5f - Height / 2) * Cell);
        private static int Index(Vector3 point) =>
            Mathf.FloorToInt(point.z / Cell + Height / 2) * Width +
            Mathf.FloorToInt(point.x / Cell + Width / 2);

        private static RectInt Cells(Bounds bounds)
        {
            // Include an agent radius around projected obstacles.
            int x = Mathf.CeilToInt((bounds.min.x - Radius) / Cell + Width / 2 - 0.5f);
            int z = Mathf.CeilToInt((bounds.min.z - Radius) / Cell + Height / 2 - 0.5f);
            int right = Mathf.FloorToInt((bounds.max.x + Radius) / Cell + Width / 2 - 0.5f);
            int top = Mathf.FloorToInt((bounds.max.z + Radius) / Cell + Height / 2 - 0.5f);
            return new RectInt(x, z, right - x + 1, top - z + 1);
        }

        public void Rebuild()
        {
            Hide();
            for (int i = 0; i < blocked.Length; i++)
                blocked[i] = i % Width == 0 || i % Width == Width - 1 ||
                    i < Width || i >= blocked.Length - Width;
            foreach (var box in transform.GetComponentsInChildren<BoxCollider>())
            {
                int layer = box.gameObject.layer;
                if (!box.enabled || (layer != 29 && layer != 30) || box.bounds.min.y > 0.18f) continue;
                var area = Cells(box.bounds);
                for (int z = Mathf.Max(0, area.yMin); z < Mathf.Min(Height, area.yMax); z++)
                for (int x = Mathf.Max(0, area.xMin); x < Mathf.Min(Width, area.xMax); x++)
                    blocked[z * Width + x] = true;
            }
            current = GridRoute.Find(blocked, Width, start, goal);
            Draw(currentLine, current, 0f);
        }

        private string Preview(Pose pose, Vector3 size, BuildSurface surface)
        {
            Vector3 side = pose.rotation * Vector3.right * size.x;
            Vector3 forward = pose.rotation * Vector3.forward * size.z;
            var dimensions = new Vector3(Mathf.Abs(side.x) + Mathf.Abs(forward.x), size.y,
                Mathf.Abs(side.z) + Mathf.Abs(forward.z));
            var area = pose.position.y > 0.18f ? new RectInt() : Cells(new Bounds(pose.position, dimensions));
            int rotation = Mathf.RoundToInt(pose.rotation.eulerAngles.y / 90f);
            if (previous.HasValue && area.Equals(previous.Value) && rotation == previousRotation)
                return rejection;
            previous = area;
            previousRotation = rotation;
            var candidate = GridRoute.Find(blocked, Width, start, goal,
                i => area.Contains(new Vector2Int(i % Width, i / Width)));
            rejection = candidate.Length == 0 ? "Entry blocked" : null;
            Hint = rejection ?? (current.SequenceEqual(candidate) ? "Route unchanged" :
                $"Detour: {(candidate.Length - current.Length) * Cell:F1} m extra");
            if (candidate.Length == 0)
            {
                candidateLine.positionCount = 2;
                var entry = DesktopRound.Entry;
                candidateLine.SetPositions(new[] { entry, entry + Vector3.up * 0.5f });
            }
            else Draw(candidateLine, candidate, 0.025f);
            return rejection;
        }

        private static void Draw(LineRenderer line, int[] route, float lift)
        {
            line.positionCount = route.Length;
            for (int i = 0; i < route.Length; i++)
                line.SetPosition(i, Point(route[i]) + Vector3.up * lift);
        }
        public void Hide()
        {
            previous = null;
            Hint = "";
            if (candidateLine != null) candidateLine.positionCount = 0;
        }
        private void OnDestroy() { if (material != null) Destroy(material); }
    }
}
