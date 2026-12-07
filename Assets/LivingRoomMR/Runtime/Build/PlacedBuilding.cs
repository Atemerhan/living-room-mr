using UnityEngine;

namespace LivingRoomMR
{
    public sealed class PlacedBuilding : MonoBehaviour
    {
        public BuildDefinition Definition;
        public BuildSurface.Kind Kind;
        public string RepositionReason;
    }
}
