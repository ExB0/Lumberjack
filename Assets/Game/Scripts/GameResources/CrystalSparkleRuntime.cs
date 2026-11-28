using System.Collections.Generic;
using UnityEngine;

namespace GameResources
{
    public sealed class CrystalSparkleRuntime : MonoBehaviour
    {
        private static readonly int SparkleTimeId = Shader.PropertyToID("_SparkleTime");

        private Renderer[] _crystalRenderers;
        private MaterialPropertyBlock _propertyBlock;

        private void Awake()
        {
            var renderers = GetComponentsInChildren<Renderer>(true);
            var crystals = new List<Renderer>(renderers.Length);

            foreach (var renderer in renderers)
            {
                var material = renderer.sharedMaterial;
                if (material != null && material.HasProperty(SparkleTimeId))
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
                _propertyBlock.SetFloat(SparkleTimeId, sparkleTime);
                renderer.SetPropertyBlock(_propertyBlock);
            }
        }
    }
}
