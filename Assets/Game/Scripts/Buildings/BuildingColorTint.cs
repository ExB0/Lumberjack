using System.Collections.Generic;
using UnityEngine;

namespace Buildings
{
    /// <summary>
    /// Brightens / saturates the house materials at runtime without touching the
    /// imported FBX materials. Runs before BuildingPartAppearance, so the split
    /// parts receive the tinted material instances.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public sealed class BuildingColorTint : MonoBehaviour
    {
        private const float MinimumBrightness = 0.5f;
        private const float MaximumBrightness = 2f;
        private const float RedLuminanceWeight = 0.2126f;
        private const float GreenLuminanceWeight = 0.7152f;
        private const float BlueLuminanceWeight = 0.0722f;

        [Header("Color")]
        [SerializeField, Range(0.5f, 2f)] private float _brightness = 1.20f;

        [SerializeField, Range(0f, 2f)] private float _saturation = 1.10f;

        [Header("Options")]
        [SerializeField] private bool _applyOnAwake = true;

        [SerializeField] private bool _skipWindowsAndMetal = true;

        private readonly List<Entry> _entries = new();
        private readonly List<Material> _instances = new();

        private bool _applied;

        private void Awake()
        {
            if (_applyOnAwake)
            {
                Apply();
            }
        }

        private void OnDestroy()
        {
            foreach (Material material in _instances)
            {
                if (material != null)
                {
                    Destroy(material);
                }
            }

            _instances.Clear();
            _entries.Clear();
        }

        [ContextMenu("Apply Color Tint")]
        public void Apply()
        {
            if (_applied)
            {
                return;
            }
            _applied = true;

            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                if (materials == null || materials.Length == 0)
                {
                    continue;
                }

                Material[] tinted = new Material[materials.Length];
                for (int i = 0; i < materials.Length; i++)
                {
                    Material source = materials[i];
                    if (source == null)
                    {
                        tinted[i] = null;
                        continue;
                    }

                    if (_skipWindowsAndMetal && IsSkipped(source.name))
                    {
                        tinted[i] = source;
                        continue;
                    }

                    string property = source.HasProperty("_BaseColor")
                        ? "_BaseColor"
                        : source.HasProperty("_Color") ? "_Color" : null;

                    if (property == null)
                    {
                        tinted[i] = source;
                        continue;
                    }

                    Material instance = new Material(source)
                    {
                        name = source.name + " (Bright)"
                    };
                    Color baseColor = instance.GetColor(property);
                    instance.SetColor(property, Tint(baseColor));

                    tinted[i] = instance;
                    _instances.Add(instance);
                    _entries.Add(new Entry
                    {
                        Material = instance,
                        Property = property,
                        BaseColor = baseColor,
                    });
                }

                renderer.sharedMaterials = tinted;
            }
        }

        [ContextMenu("Refresh Color Tint")]
        public void Refresh()
        {
            foreach (Entry entry in _entries)
            {
                if (entry.Material != null)
                {
                    entry.Material.SetColor(entry.Property, Tint(entry.BaseColor));
                }
            }
        }

        public void SetBrightness(float brightness)
        {
            _brightness = Mathf.Clamp(brightness, MinimumBrightness, MaximumBrightness);
            Refresh();
        }

        private Color Tint(Color color)
        {
            float luminance = RedLuminanceWeight * color.r + GreenLuminanceWeight * color.g + BlueLuminanceWeight * color.b;

            color.r = Mathf.Lerp(luminance, color.r, _saturation);
            color.g = Mathf.Lerp(luminance, color.g, _saturation);
            color.b = Mathf.Lerp(luminance, color.b, _saturation);

            color.r = Mathf.Clamp01(color.r * _brightness);
            color.g = Mathf.Clamp01(color.g * _brightness);
            color.b = Mathf.Clamp01(color.b * _brightness);

            return color;
        }

        private static bool IsSkipped(string materialName)
        {
            if (string.IsNullOrEmpty(materialName))
            {
                return false;
            }

            return materialName.IndexOf("Glass", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                   materialName.IndexOf("Metal", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                   materialName.IndexOf("Shadow", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                   materialName.IndexOf("Lantern", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private struct Entry
        {
            public Material Material;
            public string Property;
            public Color BaseColor;
        }
    }
}
