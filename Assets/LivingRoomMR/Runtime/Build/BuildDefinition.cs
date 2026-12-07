using UnityEngine;

namespace LivingRoomMR
{
    [CreateAssetMenu(menuName = "Living Room MR/Build Definition")]
    public sealed class BuildDefinition : ScriptableObject
    {
        public string definitionId;
        public GameObject prefab;
        public GameObject previewPrefab;
        // The prefab pivot is centered at the bottom of this envelope.
        public Vector3 size = new Vector3(0.24f, 0.35f, 0.24f);
        public BuildSurface.Kind allowedSurfaces = BuildSurface.Kind.Floor | BuildSurface.Kind.Table;
    }
}
