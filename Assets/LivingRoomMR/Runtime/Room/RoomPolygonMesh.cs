using System.Collections.Generic;
using UnityEngine;

namespace LivingRoomMR
{
    public static class RoomPolygonMesh
    {
        // Input is a simple outline in a horizontal local XZ plane.
        public static Mesh Create(Vector2[] outline, string meshName)
        {
            if (outline == null || outline.Length < 3)
                return null;

            const float epsilon = 0.000001f;
            var remaining = new List<int>(outline.Length);
            for (int i = 0; i < outline.Length; i++)
            {
                if (remaining.Count == 0 ||
                    (outline[remaining[remaining.Count - 1]] - outline[i]).sqrMagnitude > epsilon * epsilon)
                    remaining.Add(i);
            }
            if (remaining.Count > 1 &&
                (outline[remaining[0]] - outline[remaining[remaining.Count - 1]]).sqrMagnitude <= epsilon * epsilon)
                remaining.RemoveAt(remaining.Count - 1);

            float area = 0f;
            for (int i = 0; i < remaining.Count; i++)
                area += Cross(outline[remaining[i]], outline[remaining[(i + 1) % remaining.Count]]);
            if (remaining.Count < 3 || Mathf.Abs(area) <= epsilon)
                return null;
            // Clockwise XZ triangles face +Y.
            if (area > 0f)
                remaining.Reverse();

            var triangles = new List<int>((remaining.Count - 2) * 3);
            while (remaining.Count > 3)
            {
                bool clipped = false;
                for (int i = 0; i < remaining.Count; i++)
                {
                    int a = remaining[(i + remaining.Count - 1) % remaining.Count];
                    int b = remaining[i];
                    int c = remaining[(i + 1) % remaining.Count];
                    float turn = Cross(outline[b] - outline[a], outline[c] - outline[b]);
                    if (Mathf.Abs(turn) <= epsilon &&
                        Vector2.Dot(outline[b] - outline[a], outline[c] - outline[b]) >= 0f)
                    {
                        remaining.RemoveAt(i);
                        clipped = true;
                        break;
                    }
                    if (turn >= -epsilon || ContainsVertex(outline, remaining, a, b, c))
                        continue;

                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(c);
                    remaining.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped)
                    return null;
            }
            if (Cross(outline[remaining[1]] - outline[remaining[0]],
                      outline[remaining[2]] - outline[remaining[0]]) >= -epsilon)
                return null;
            triangles.AddRange(remaining);

            var vertices = new Vector3[outline.Length];
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = new Vector3(outline[i].x, 0f, outline[i].y);
            var mesh = new Mesh { name = meshName, vertices = vertices, triangles = triangles.ToArray() };
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            return mesh;
        }

        private static bool ContainsVertex(Vector2[] outline, List<int> indices, int a, int b, int c)
        {
            foreach (int index in indices)
            {
                if (index == a || index == b || index == c)
                    continue;
                Vector2 point = outline[index];
                if (Cross(outline[b] - outline[a], point - outline[a]) <= 0f &&
                    Cross(outline[c] - outline[b], point - outline[b]) <= 0f &&
                    Cross(outline[a] - outline[c], point - outline[c]) <= 0f)
                    return true;
            }
            return false;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
