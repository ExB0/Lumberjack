using UnityEngine;

namespace CameraOcclusion
{
    internal sealed class OcclusionRenderer
    {
        public Renderer Renderer;
        public Material[] OriginalMaterials;
        public Material[] FadeMaterials;
    }
}
