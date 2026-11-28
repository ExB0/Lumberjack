using UnityEngine;

namespace Water
{
    [ExecuteAlways]
    public class FoamTextureBaker : MonoBehaviour
    {
        private const int FoamNoiseSeed = 12345;
        private const float InitialCellDistance = 999f;
        private static readonly int s_foamTexId = Shader.PropertyToID("_FoamTex");
        private static readonly int s_foamTexMinId = Shader.PropertyToID("_FoamTexMin");
        private static readonly int s_foamTexSizeId = Shader.PropertyToID("_FoamTexSize");

        [Header("Размер текстуры")]
        [Range(64, 2048)] public int resolution = 512;

        [Header("Ячейки")]
        [Range(4, 64)] public int cellCount = 10;

        [Range(0f, 1f)] public float randomness = 0.8f;

        [Header("Рёбра")]
        [Range(0.001f, 0.2f)] public float edgeWidth = 0.06f;

        [Range(0.001f, 0.2f)] public float edgeSoftness = 0.04f;

        [Header("Мир (границы)")]
        public Vector2 worldMin = new Vector2(-50, -50);

        public Vector2 worldMax = new Vector2(50, 50);

        [Header("Результат")]
        public Texture2D foamTexture;

        private void OnEnable() => Bake();

        private void OnValidate()
        {
            if (isActiveAndEnabled && !Application.isPlaying)
            {
                Bake();
            }
        }

        [ContextMenu("Bake")]
        public void Bake()
        {
            foamTexture = new Texture2D(resolution, resolution, TextureFormat.R8, false);
            foamTexture.wrapMode = TextureWrapMode.Clamp;
            foamTexture.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[resolution * resolution];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
            }

            // Генерируем случайные точки ячеек
            var points = new Vector2[cellCount * cellCount];
            var rng = new System.Random(FoamNoiseSeed);
            for (int y = 0; y < cellCount; y++)
            {
                for (int x = 0; x < cellCount; x++)
                {
                    float cx = (x + 0.5f) / cellCount;
                    float cy = (y + 0.5f) / cellCount;
                    cx += ((float)rng.NextDouble() - 0.5f) / cellCount * randomness;
                    cy += ((float)rng.NextDouble() - 0.5f) / cellCount * randomness;
                    points[y * cellCount + x] = new Vector2(cx, cy);
                }
            }

            // Для каждого пикселя — расстояние до 2 ближайших ячеек
            for (int py = 0; py < resolution; py++)
            {
                for (int px = 0; px < resolution; px++)
                {
                    float u = (px + 0.5f) / resolution;
                    float v = (py + 0.5f) / resolution;

                    float f1 = InitialCellDistance, f2 = InitialCellDistance;
                    for (int k = 0; k < points.Length; k++)
                    {
                        float dx = u - points[k].x;
                        float dy = v - points[k].y;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d < f1)
                        {
                            f2 = f1;
                            f1 = d;
                        }
                        else if (d < f2)
                        {
                            f2 = d;
                        }
                    }

                    float edge = f2 - f1;
                    float t = Mathf.InverseLerp(edgeWidth, edgeWidth + edgeSoftness, edge);
                    float foam = 1f - t;  // 1 на ребре, 0 внутри ячейки

                    byte value = (byte)(Mathf.Clamp01(foam) * byte.MaxValue);
                    pixels[py * resolution + px] = new Color32(value, value, value, byte.MaxValue);
                }
            }

            foamTexture.SetPixels32(pixels);
            foamTexture.Apply();

            // Передаём в шейдер глобально
            Shader.SetGlobalTexture(s_foamTexId, foamTexture);
            Shader.SetGlobalVector(s_foamTexMinId, new Vector4(worldMin.x, worldMin.y, 0, 0));
            Shader.SetGlobalVector(s_foamTexSizeId, new Vector4(
                worldMax.x - worldMin.x,
                worldMax.y - worldMin.y, 0, 0));
        }
    }
}