using System;
using UnityEngine;

namespace LivingRoomMR
{
    public sealed class BuildSurface : MonoBehaviour
    {
        [Flags]
        public enum Kind { Floor = 1, Table = 2 }

        [SerializeField] private Kind kind;
        [SerializeField] private Vector2[] outline;
        public Kind SurfaceKind => kind;

        public void Configure(Kind surfaceKind, Vector2[] localOutline)
        {
            kind = surfaceKind;
            outline = localOutline;
        }

        public Vector3 Snap(Vector3 hit, float step)
        {
            Vector3 local = transform.InverseTransformPoint(hit);
            if (step > 0f)
            {
                local.x = Mathf.Round(local.x / step) * step;
                local.z = Mathf.Round(local.z / step) * step;
            }
            local.y = 0f;
            return transform.TransformPoint(local);
        }

        public bool ContainsFootprint(Pose pose, Vector2 halfSize)
        {
            if (outline == null || outline.Length < 3)
                return false;

            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 corner = pose.position + pose.rotation *
                    new Vector3(x * halfSize.x, 0f, z * halfSize.y);
                Vector3 local = transform.InverseTransformPoint(corner);
                if (!Contains(new Vector2(local.x, local.z)))
                    return false;
            }

            // A concave boundary can enter the rectangle while all four corners are inside.
            Quaternion inverse = Quaternion.Inverse(pose.rotation);
            Vector2 previous = FootprintLocal(outline[outline.Length - 1], pose.position, inverse);
            foreach (Vector2 vertex in outline)
            {
                Vector2 next = FootprintLocal(vertex, pose.position, inverse);
                if (SegmentIntersectsBox(previous, next, halfSize))
                    return false;
                previous = next;
            }
            return true;
        }

        private bool Contains(Vector2 point)
        {
            bool inside = false;
            Vector2 previous = outline[outline.Length - 1];
            foreach (Vector2 next in outline)
            {
                if ((previous.y > point.y) != (next.y > point.y) &&
                    point.x < previous.x + (next.x - previous.x) *
                    (point.y - previous.y) / (next.y - previous.y))
                    inside = !inside;
                previous = next;
            }
            return inside;
        }

        private Vector2 FootprintLocal(Vector2 point, Vector3 center, Quaternion inverse)
        {
            Vector3 world = transform.TransformPoint(point.x, 0f, point.y);
            Vector3 local = inverse * (world - center);
            return new Vector2(local.x, local.z);
        }

        private static bool SegmentIntersectsBox(Vector2 a, Vector2 b, Vector2 halfSize)
        {
            float start = 0f;
            float end = 1f;
            return ClipAxis(a.x, b.x - a.x, halfSize.x, ref start, ref end) &&
                   ClipAxis(a.y, b.y - a.y, halfSize.y, ref start, ref end);
        }

        private static bool ClipAxis(float startAxis, float delta, float halfSize,
            ref float start, ref float end)
        {
            if (Mathf.Abs(delta) < 0.000001f)
                return Mathf.Abs(startAxis) <= halfSize;
            float first = (-halfSize - startAxis) / delta;
            float last = (halfSize - startAxis) / delta;
            start = Mathf.Max(start, Mathf.Min(first, last));
            end = Mathf.Min(end, Mathf.Max(first, last));
            return start <= end;
        }

        public static Vector2[] Rectangle(float width, float depth)
        {
            float x = width * 0.5f;
            float z = depth * 0.5f;
            return new[] { new Vector2(-x, -z), new Vector2(x, -z),
                           new Vector2(x, z), new Vector2(-x, z) };
        }
    }
}
