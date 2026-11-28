using UnityEngine;

namespace Water
{
    [RequireComponent(typeof(Renderer))]
    [ExecuteAlways]
    public class WaterSettingsController : MonoBehaviour
    {
        private static readonly Color s_calmBaseColor = new Color(0.54f, 0.95f, 0.99f, 0.5f);
        private static readonly Color s_calmCellColor = new Color(0.1f, 0.5f, 0.8f, 1f);
        private static readonly Color s_calmLineColor = new Color(1f, 1f, 1f, 0.3f);
        private const float CalmFoamIntensity = 0.3f;
        private const float CalmFoamDepth = 0.7f;
        private const float CalmWaveHeight = 0.2f;
        private const float CalmWaveFrequency = 0.3f;
        private static readonly Color s_stormBaseColor = new Color(0.2f, 0.3f, 0.4f, 0.8f);
        private static readonly Color s_stormCellColor = new Color(0.05f, 0.15f, 0.3f, 1f);
        private static readonly Color s_stormLineColor = new Color(0.8f, 0.9f, 1f, 1f);
        private const float StormFoamIntensity = 2.0f;
        private const float StormFoamDepth = 0.15f;
        private const float StormFoamWidth = 0.2f;
        private const float StormWaveHeight = 1.5f;
        private const float StormWaveFrequency = 1.5f;
        private static readonly Color s_fogBaseColor = new Color(0.6f, 0.7f, 0.75f, 0.9f);
        private static readonly Color s_fogCellColor = new Color(0.4f, 0.5f, 0.55f, 1f);
        private static readonly Color s_fogLineColor = new Color(0.9f, 0.9f, 0.9f, 0.5f);
        private const float FogAmbientStrength = 0.7f;
        private const float FogDiffuseStrength = 0.3f;
        private const float FogFoamIntensity = 0.1f;
        private const float FogFoamDepth = 0.9f;
        private const float MinimumFoamWidth = 0.01f;
        private const float MaximumFoamWidth = 0.5f;
        private const float MaximumFoamIntensity = 2f;
        private static readonly int s_baseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int s_specColorId = Shader.PropertyToID("_SpecColor");
        private static readonly int s_shininessId = Shader.PropertyToID("_Shininess");
        private static readonly int s_waterTexId = Shader.PropertyToID("_WaterTex");
        private static readonly int s_waterTexTilingId = Shader.PropertyToID("_WaterTexTiling");
        private static readonly int s_waterTexColorId = Shader.PropertyToID("_WaterTexColor");
        private static readonly int s_lineColorId = Shader.PropertyToID("_LineColor");
        private static readonly int s_cellColorId = Shader.PropertyToID("_CellColor");
        private static readonly int s_ambientStrengthId = Shader.PropertyToID("_AmbientStrength");
        private static readonly int s_diffuseStrengthId = Shader.PropertyToID("_DiffuseStrength");
        private static readonly int s_specularStrengthId = Shader.PropertyToID("_SpecularStrength");
        private static readonly int s_shoreTexId = Shader.PropertyToID("_ShoreTex");
        private static readonly int s_invFadeParemeterId = Shader.PropertyToID("_InvFadeParemeter");
        private static readonly int s_bumpTilingId = Shader.PropertyToID("_BumpTiling");
        private static readonly int s_bumpDirectionId = Shader.PropertyToID("_BumpDirection");
        private static readonly int s_foamId = Shader.PropertyToID("_Foam");
        private static readonly int s_isInnerAlphaBlendOrColorId = Shader.PropertyToID("_isInnerAlphaBlendOrColor");
        private static readonly int s_foamDepthId = Shader.PropertyToID("_FoamDepth");
        private static readonly int s_foamWidthId = Shader.PropertyToID("_FoamWidth");
        private static readonly int s_foamIntensityId = Shader.PropertyToID("_FoamIntensity");

        [Header("=== BASE ===")]
        [ColorUsage(false, true)]
        [Tooltip("Основной цвет воды (умножается на ambient и diffuse)")]
        public Color baseColor = new Color(0.54f, 0.95f, 0.99f, 0.5f);

        [ColorUsage(false, true)]
        [Tooltip("Цвет блика (specular)")]
        public Color specColor = Color.white;

        [Range(0.1f, 200f)]
        [Tooltip("Ширина блика. Чем больше — тем меньше пятно")]
        public float shininess = 10f;

        [Header("=== WATER TEXTURE (Voronoi) ===")]
        [Tooltip("Текстура ячеек Вороного (белые линии на чёрном фоне)")]
        public Texture2D waterTex;

        [Tooltip("X,Y = тайлинг, Z,W = смещение")]
        public Vector4 waterTexTiling = new Vector4(3, 3, 0, 0);

        [ColorUsage(false, true)]
        [Tooltip("Яркость текстуры воды")]
        public Color waterTexColor = Color.white;

        [Header("=== VORONOI COLORS ===")]
        [ColorUsage(false, true)]
        [Tooltip("Цвет линий между ячейками")]
        public Color lineColor = Color.white;

        [ColorUsage(false, true)]
        [Tooltip("Цвет внутри ячеек (цвет моря)")]
        public Color cellColor = new Color(0.1f, 0.4f, 0.7f, 1f);

        [Header("=== LIGHTING ===")]
        [Range(0f, 1f)]
        [Tooltip("Сила ambient (общего света)")]
        public float ambientStrength = 0.35f;

        [Range(0f, 2f)]
        [Tooltip("Сила diffuse (основного света)")]
        public float diffuseStrength = 0.65f;

        [Range(0f, 2f)]
        [Tooltip("Сила specular (блика)")]
        public float specularStrength = 0.5f;

        [Header("=== SHORE & FOAM ===")]
        [Tooltip("Текстура пены (шум)")]
        public Texture2D shoreTex;

        [Tooltip("X = Edge blend, Y = Shore, Z = Distance scale, W = Inner blend")]
        public Vector4 invFadeParameter = new Vector4(0.2f, 0.39f, 0.5f, 1.0f);

        [Tooltip("Тайлинг пены (XY tiling, ZW offset)")]
        public Vector4 bumpTiling = new Vector4(1, 1, -2, 3);

        [Tooltip("Направление движения пены")]
        public Vector4 bumpDirection = new Vector4(1, 1, -1, 1);

        [Tooltip("X = Интенсивность пены, Y = Порог пены")]
        public Vector4 foam = new Vector4(0.1f, 0.375f, 0, 0);

        [Header("=== FOAM DEPTH ===")]
        [Range(0f, 1f)]
        [Tooltip("0 = пена везде, 1 = пена только на пиках")]
        public float foamDepth = 0.3f;

        [Range(0.01f, 0.5f)]
        [Tooltip("Ширина перехода пены")]
        public float foamWidth = 0.1f;

        [Range(0f, 2f)]
        [Tooltip("Общая интенсивность пены")]
        public float foamIntensity = 1f;

        [Header("=== OPTIONS ===")]
        [Range(0, 1)]
        [Tooltip("0 = Fade inner to color, 1 = Fade inner to alpha")]
        public float isInnerAlphaBlendOrColor = 0f;

        [Header("=== WAVES (для LowPolyWater) ===")]
        [Range(0f, 2f)]
        public float waveHeight = 0.5f;

        [Range(0.1f, 5f)]
        public float waveFrequency = 0.5f;

        [Range(0.1f, 5f)]
        public float waveLength = 0.75f;

        public Vector3 waveOriginPosition = Vector3.zero;

        [Header("=== PRESETS ===")]
        [Tooltip("Нажмите, чтобы применить пресет 'Штиль'")]
        public bool applyCalmPreset = false;

        [Tooltip("Нажмите, чтобы применить пресет 'Шторм'")]
        public bool applyStormPreset = false;

        [Tooltip("Нажмите, чтобы применить пресет 'Туман'")]
        public bool applyFogPreset = false;

        private Material _mat;
        private Renderer _rend;
        private LowPolyOcean _lowPolyWater;

        private void Awake()
        {
            _rend = GetComponent<Renderer>();
            if (_rend != null)
            {
                _mat = _rend.material;
            }
            _lowPolyWater = GetComponent<LowPolyOcean>();
        }

        private void Start()
        {
            ApplyAll();
        }

        private void OnValidate()
        {
            if (_mat != null)
            {
                ApplyAll();
            }

            //if (_lowPolyWater != null)
            //{
            //    _lowPolyWater.WaveHeight = waveHeight;
            //    _lowPolyWater.WaveFrequency = waveFrequency;
            //    _lowPolyWater.WaveLength = waveLength;
            //    _lowPolyWater.WaveOriginPosition = waveOriginPosition;
            //}
        }

        private void Update()
        {
            if (applyCalmPreset)
            {
                ApplyCalmPreset();
                applyCalmPreset = false;
            }
            if (applyStormPreset)
            {
                ApplyStormPreset();
                applyStormPreset = false;
            }
            if (applyFogPreset)
            {
                ApplyFogPreset();
                applyFogPreset = false;
            }
        }

        public void ApplyAll()
        {
            if (_mat == null)
            {
                return;
            }

            _mat.SetColor(s_baseColorId, baseColor);
            _mat.SetColor(s_specColorId, specColor);
            _mat.SetFloat(s_shininessId, shininess);

            if (waterTex != null)
            {
                _mat.SetTexture(s_waterTexId, waterTex);
            }
            _mat.SetVector(s_waterTexTilingId, waterTexTiling);
            _mat.SetColor(s_waterTexColorId, waterTexColor);

            _mat.SetColor(s_lineColorId, lineColor);
            _mat.SetColor(s_cellColorId, cellColor);

            _mat.SetFloat(s_ambientStrengthId, ambientStrength);
            _mat.SetFloat(s_diffuseStrengthId, diffuseStrength);
            _mat.SetFloat(s_specularStrengthId, specularStrength);

            if (shoreTex != null)
            {
                _mat.SetTexture(s_shoreTexId, shoreTex);
            }
            _mat.SetVector(s_invFadeParemeterId, invFadeParameter);
            _mat.SetVector(s_bumpTilingId, bumpTiling);
            _mat.SetVector(s_bumpDirectionId, bumpDirection);
            _mat.SetVector(s_foamId, foam);

            _mat.SetFloat(s_foamDepthId, foamDepth);
            _mat.SetFloat(s_foamWidthId, foamWidth);
            _mat.SetFloat(s_foamIntensityId, foamIntensity);

            _mat.SetFloat(s_isInnerAlphaBlendOrColorId, isInnerAlphaBlendOrColor);
        }

        public void SetBaseColor(Color c)
        {
            baseColor = c;
            _mat.SetColor(s_baseColorId, c);
        }

        public void SetSpecColor(Color c)
        {
            specColor = c;
            _mat.SetColor(s_specColorId, c);
        }

        public void SetShininess(float v)
        {
            shininess = v;
            _mat.SetFloat(s_shininessId, v);
        }

        public void SetWaterTexture(Texture2D t)
        {
            waterTex = t;
            _mat.SetTexture(s_waterTexId, t);
        }

        public void SetWaterTexTiling(Vector4 v)
        {
            waterTexTiling = v;
            _mat.SetVector(s_waterTexTilingId, v);
        }

        public void SetWaterTexColor(Color c)
        {
            waterTexColor = c;
            _mat.SetColor(s_waterTexColorId, c);
        }

        public void SetLineColor(Color c)
        {
            lineColor = c;
            _mat.SetColor(s_lineColorId, c);
        }

        public void SetCellColor(Color c)
        {
            cellColor = c;
            _mat.SetColor(s_cellColorId, c);
        }

        public void SetAmbientStrength(float v)
        {
            ambientStrength = v;
            _mat.SetFloat(s_ambientStrengthId, v);
        }

        public void SetDiffuseStrength(float v)
        {
            diffuseStrength = v;
            _mat.SetFloat(s_diffuseStrengthId, v);
        }

        public void SetSpecularStrength(float v)
        {
            specularStrength = v;
            _mat.SetFloat(s_specularStrengthId, v);
        }

        public void SetShoreTexture(Texture2D t)
        {
            shoreTex = t;
            _mat.SetTexture(s_shoreTexId, t);
        }

        public void SetInvFadeParameter(Vector4 v)
        {
            invFadeParameter = v;
            _mat.SetVector(s_invFadeParemeterId, v);
        }

        public void SetBumpTiling(Vector4 v)
        {
            bumpTiling = v;
            _mat.SetVector(s_bumpTilingId, v);
        }

        public void SetBumpDirection(Vector4 v)
        {
            bumpDirection = v;
            _mat.SetVector(s_bumpDirectionId, v);
        }

        public void SetFoam(Vector4 v)
        {
            foam = v;
            _mat.SetVector(s_foamId, v);
        }

        public void SetFoamDepth(float v)
        {
            foamDepth = Mathf.Clamp01(v);
            _mat.SetFloat(s_foamDepthId, foamDepth);
        }

        public void SetFoamWidth(float v)
        {
            foamWidth = Mathf.Clamp(v, MinimumFoamWidth, MaximumFoamWidth);
            _mat.SetFloat(s_foamWidthId, foamWidth);
        }

        public void SetFoamIntensity(float v)
        {
            foamIntensity = Mathf.Clamp(v, 0f, MaximumFoamIntensity);
            _mat.SetFloat(s_foamIntensityId, foamIntensity);
        }

        public void SetInnerBlendMode(float v)
        {
            isInnerAlphaBlendOrColor = v;
            _mat.SetFloat(s_isInnerAlphaBlendOrColorId, v);
        }

        public void ApplyCalmPreset()
        {
            baseColor = s_calmBaseColor;
            cellColor = s_calmCellColor;
            lineColor = s_calmLineColor;
            foamIntensity = CalmFoamIntensity;
            foamDepth = CalmFoamDepth;
            waveHeight = CalmWaveHeight;
            waveFrequency = CalmWaveFrequency;
            ApplyAll();
        }

        public void ApplyStormPreset()
        {
            baseColor = s_stormBaseColor;
            cellColor = s_stormCellColor;
            lineColor = s_stormLineColor;
            foamIntensity = StormFoamIntensity;
            foamDepth = StormFoamDepth;
            foamWidth = StormFoamWidth;
            waveHeight = StormWaveHeight;
            waveFrequency = StormWaveFrequency;
            ApplyAll();
        }

        public void ApplyFogPreset()
        {
            baseColor = s_fogBaseColor;
            cellColor = s_fogCellColor;
            lineColor = s_fogLineColor;
            ambientStrength = FogAmbientStrength;
            diffuseStrength = FogDiffuseStrength;
            foamIntensity = FogFoamIntensity;
            foamDepth = FogFoamDepth;
            ApplyAll();
        }
    }
}