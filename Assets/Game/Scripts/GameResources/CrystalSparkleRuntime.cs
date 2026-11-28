using System.Collections.Generic;
using UnityEngine;

namespace GameResources
{
    public sealed class CrystalSparkleRuntime : MonoBehaviour
    {
        private static readonly int s_sparkleTimeId = Shader.PropertyToID("_SparkleTime");

        private Renderer[] _crystalRenderers;
        private MaterialPropertyBlock _propertyBlock;

        private void Awake()
        {
            var renderers = GetComponentsInChildren<Renderer>(true);
            var crystals = new List<Renderer>(renderers.Length);

            foreach (var renderer in renderers)
            {
                var material = renderer.sharedMaterial;
                if (material != null && material.HasProperty(s_sparkleTimeId))
                {
                    crystals.Add(renderer);
                }
            }

            _crystalRenderers = crystals.ToArray();
            _propertyBlock = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (!Application.isPlaying || _crystalRenderers == null)
            {
                return;
            }

            var sparkleTime = Time.time;
            foreach (var renderer in _crystalRenderers)
            {
                renderer.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetFloat(s_sparkleTimeId, sparkleTime);
                renderer.SetPropertyBlock(_propertyBlock);
            }
        }
    }
}
