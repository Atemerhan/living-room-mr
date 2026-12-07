using System;
using UnityEditor;
using UnityEngine;

namespace LivingRoomMR
{
    public static class PlacementChecks
    {
        [MenuItem("Living Room MR/Run Placement Checks")]
        public static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first");
            var root = new GameObject("Placement checks");
            var definition = ScriptableObject.CreateInstance<BuildDefinition>();
            try
            {
                var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
                table.transform.SetParent(root.transform);
                table.transform.position = new Vector3(500f, 0f, 500f);
                table.layer = 28;
                var collider = table.GetComponent<BoxCollider>();
                collider.center = Vector3.down * 0.5f;
                var surface = table.AddComponent<BuildSurface>();
                surface.Configure(BuildSurface.Kind.Table, BuildSurface.Rectangle(1f, 1f));
                var pose = new Pose(table.transform.position + Vector3.right * 0.36f, Quaternion.identity);
                var half = new Vector2(0.09f, 0.22f);
                Check(surface.ContainsFootprint(pose, half), "short side fits");
                pose.rotation = Quaternion.Euler(0f, 90f, 0f);
                Check(!surface.ContainsFootprint(pose, half), "rotation crosses edge");
                definition.prefab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                definition.prefab.transform.SetParent(root.transform);
                definition.prefab.SetActive(false);
                var builder = root.AddComponent<BuildController>();
                builder.Configure(definition, (1 << 28) | (1 << 30), (1 << 28) | (1 << 30), 30, root.transform);
                int count = 0;
                GameObject placed = null;
                builder.Placed += (d, p, s) => { count++; placed = p; };
                var ray = new Ray(table.transform.position + Vector3.up * 2f, Vector3.down);
                Physics.SyncTransforms();
                builder.BeginFrame(ray, true, false);
                builder.BeginFrame(ray, true, true);
                builder.BeginFrame(ray, false, true);
                builder.BeginFrame(ray, true, true);
                builder.BeginFrame(ray, true, false);
                Check(count == 0, "tracking recovery consumes release");
                builder.BeginFrame(ray, true, true);
                builder.BeginFrame(ray, true, false);
                Check(count == 1, "fresh pinch places once");
                builder.BeginFrame(ray, true, true);
                builder.BeginFrame(ray, true, false);
                Check(count == 1, "occupied target rejected");
                builder.SetRoomReady(false);
                table.SetActive(false);
                builder.SetRoomReady(true);
                Check(!placed.activeSelf && placed.GetComponent<PlacedBuilding>().RepositionReason != null,
                    "lost support requires reposition");
                Debug.Log("Placement checks passed");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(definition);
            }
        }
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
    }
}
