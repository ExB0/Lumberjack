using UnityEngine;

namespace Buildings
{
    internal sealed class BuildingPart
    {
        public Transform Transform;
        public MeshRenderer Renderer;
        public Vector3 BasePosition;
        public Vector3 BaseScale;
        public int GroupIndex;
        public int OrderInGroup;
        public float CenterY;
        public float Delay;
    }
}
