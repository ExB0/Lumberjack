
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace CameraOcclusion
{
    public class OcclusionTarget : MonoBehaviour
    {
        private const int TransparentRenderQueue = 3000;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int CutoffId = Shader.PropertyToID("_Cutoff");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int MetallicMapId = Shader.PropertyToID("_MetallicGlossMap");
        private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");
        private static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");
        private static readonly int BumpScaleId = Shader.PropertyToID("_BumpScale");
        private static readonly int OcclusionMapId = Shader.PropertyToID("_OcclusionMap");
        private static readonly int OcclusionStrengthId = Shader.PropertyToID("_OcclusionStrength");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int FadeAlphaId = Shader.PropertyToID("_OcclusionAlpha");
        private static readonly int AlphaClipId = Shader.PropertyToID("_UseAlphaClip");

        [Header("Fade")]
        [SerializeField, Range(0.05f, 0.9f)] private float _fadeAlpha = 0.2f;
        [SerializeField, Min(0f)] private float _fadeDuration = 0.2f;
        [SerializeField] private Shader _fadeShader;

        private readonly List<RendererData> _renderers = new();

        private Tween _fadeTween;
        private float _currentAlpha = 1f;
        private bool _isFaded;
        private bool _initialized;

        private class RendererData
        {
            public Renderer Renderer;
            public Material[] OriginalMaterials;
            public Material[] FadeMaterials;
        }

        private void Awake()
        {
            if (!ValidateShader())
            {
                return;
            }

            CacheRenderers();
            _initialized = true;
        }

        private void OnDisable()
        {
            _fadeTween?.Kill();
            _fadeTween = null;

            if (!_initialized)
            {
                return;
            }

            _isFaded = false;
            _currentAlpha = 1f;

            SetAlpha(1f);
            SetMaterials(false);
        }

        private void OnDestroy()
        {
            _fadeTween?.Kill();

            foreach (var data in _renderers)
            {
                DestroyFadeMaterials(data);
            }

            _renderers.Clear();
        }

        private bool ValidateShader()
        {
            if (_fadeShader != null)
            {
                return true;
            }

            Debug.LogError("Fade Shader is not assigned!", this);
            enabled = false;

            return false;
        }

        private void CacheRenderers()
        {
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is ParticleSystemRenderer)
                {
                    continue;
                }

                CacheRenderer(renderer);
            }
        }

        private void CacheRenderer(Renderer renderer)
        {
            var originalMaterials = renderer.sharedMaterials;
            var fadeMaterials = CreateFadeMaterials(originalMaterials);

            if (fadeMaterials == null)
            {
                return;
            }

            _renderers.Add(new RendererData
            {
                Renderer = renderer,
                OriginalMaterials = originalMaterials,
                FadeMaterials = fadeMaterials
            });
        }

        private Material[] CreateFadeMaterials(Material[] originals)
        {
            var materials = new Material[originals.Length];
            bool hasMaterials = false;

            for (int i = 0; i < originals.Length; i++)
            {
                if (originals[i] == null)
                {
                    continue;
                }

                materials[i] = CreateFadeMaterial(originals[i]);
                hasMaterials = true;
            }

            return hasMaterials ? materials : null;
        }

        private Material CreateFadeMaterial(Material source)
        {
            var material = new Material(_fadeShader)
            {
                name = $"{source.name} (Occlusion Fade)",
                enableInstancing = source.enableInstancing,
                renderQueue = TransparentRenderQueue
            };

            CopyProperties(source, material);
            SetupAlphaClipping(source, material);

            material.SetFloat(FadeAlphaId, 1f);

            return material;
        }

        private void CopyProperties(Material source, Material target)
        {
            CopyColor(source, target, ColorId);
            CopyColor(source, target, EmissionColorId);

            CopyTexture(source, target, MainTexId);
            CopyTexture(source, target, MetallicMapId);
            CopyTexture(source, target, BumpMapId);
            CopyTexture(source, target, OcclusionMapId);
            CopyTexture(source, target, EmissionMapId);

            CopyFloat(source, target, CutoffId);
            CopyFloat(source, target, MetallicId);
            CopyFloat(source, target, GlossinessId);
            CopyFloat(source, target, BumpScaleId);
            CopyFloat(source, target, OcclusionStrengthId);
        }

        private void CopyColor(Material source, Material target, int propertyId)
        {
            if (!HasProperty(source, target, propertyId))
            {
                return;
            }

            target.SetColor(propertyId, source.GetColor(propertyId));
        }

        private void CopyFloat(Material source, Material target, int propertyId)
        {
            if (!HasProperty(source, target, propertyId))
            {
                return;
            }

            target.SetFloat(propertyId, source.GetFloat(propertyId));
        }

        private void CopyTexture(Material source, Material target, int propertyId)
        {
            if (!HasProperty(source, target, propertyId))
            {
                return;
            }

            target.SetTexture(propertyId, source.GetTexture(propertyId));
            target.SetTextureScale(propertyId, source.GetTextureScale(propertyId));
            target.SetTextureOffset(propertyId, source.GetTextureOffset(propertyId));
        }

        private bool HasProperty(Material source, Material target, int propertyId)
        {
            return source.HasProperty(propertyId) &&
                   target.HasProperty(propertyId);
        }

        private void SetupAlphaClipping(Material source, Material target)
        {
            bool useAlphaClip =
                source.IsKeywordEnabled("_ALPHATEST_ON") ||
                (source.HasProperty("_Mode") &&
                 Mathf.RoundToInt(source.GetFloat("_Mode")) == 1);

            target.SetFloat(AlphaClipId, useAlphaClip ? 1f : 0f);

            if (source.HasProperty(CutoffId))
            {
                target.SetFloat(CutoffId, source.GetFloat(CutoffId));
            }
        }

        public void SetFaded(bool faded)
        {
            if (!_initialized || _isFaded == faded)
            {
                return;
            }

            _isFaded = faded;

            _fadeTween?.Kill();

            if (faded)
            {
                SetMaterials(true);
            }

            float targetAlpha = faded ? _fadeAlpha : 1f;

            _fadeTween = DOTween.To(() =>
            _currentAlpha,
            SetAlpha,
            targetAlpha,
            _fadeDuration)
                .SetEase(Ease.OutQuad)
                .OnComplete(OnFadeComplete);
        }

        private void SetAlpha(float alpha)
        {
            _currentAlpha = alpha;

            foreach (var data in _renderers)
            {
                if (data.FadeMaterials == null)
                {
                    continue;
                }

                foreach (var material in data.FadeMaterials)
                {
                    if (material != null)
                    {
                        material.SetFloat(FadeAlphaId, alpha);
                    }
                }
            }
        }

        private void OnFadeComplete()
        {
            if (!_isFaded)
            {
                SetMaterials(false);
            }

            _fadeTween = null;
        }

        private void SetMaterials(bool faded)
        {
            foreach (var data in _renderers)
            {
                if (data.Renderer == null)
                {
                    continue;
                }

                data.Renderer.sharedMaterials =
                    faded ? data.FadeMaterials : data.OriginalMaterials;
            }
        }

        private void DestroyFadeMaterials(RendererData data)
        {
            if (data.FadeMaterials == null)
            {
                return;
            }

            foreach (var material in data.FadeMaterials)
            {
                if (material != null)
                {
                    Destroy(material);
                }
            }
        }
    }
}