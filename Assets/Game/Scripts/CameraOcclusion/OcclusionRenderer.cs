using UnityEngine;

namespace CameraOcclusion
{
    internal sealed class OcclusionRenderer
    {
        private readonly Renderer _renderer;
        private readonly Material[] _originalMaterials;
        private readonly Material[] _fadeMaterials;

        public OcclusionRenderer(Renderer renderer, Material[] originalMaterials, Material[] fadeMaterials)
        {
            _renderer = renderer;
            _originalMaterials = originalMaterials;
            _fadeMaterials = fadeMaterials;
        }

        public Renderer Renderer => _renderer;

        public Material[] OriginalMaterials => _originalMaterials;

        public Material[] FadeMaterials => _fadeMaterials;
    }
}