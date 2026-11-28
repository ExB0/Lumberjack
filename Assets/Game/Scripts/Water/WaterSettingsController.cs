using UnityEngine;

namespace Water
{
    [RequireComponent(typeof(Renderer))]
    [ExecuteAlways]
    public class WaterSettingsController : MonoBehaviour
    {
        private static readonly Color CalmBaseColor = new Color(0.54f, 0.95f, 0.99f, 0.5f);
        private static readonly Color CalmCellColor = new Color(0.1f, 0.5f, 0.8f, 1f);
        private static readonly Color CalmLineColor = new Color(1f, 1f, 1f, 0.3f);
        private const float CalmFoamIntensity = 0.3f;
        private const float CalmFoamDepth = 0.7f;
        private const float CalmWaveHeight = 0.2f;
        private const float CalmWaveFrequency = 0.3f;
        private static readonly Color StormBaseColor = new Color(0.2f, 0.3f, 0.4f, 0.8f);
        private static readonly Color StormCellColor = new Color(0.05f, 0.15f, 0.3f, 1f);
        private static readonly Color StormLineColor = new Color(0.8f, 0.9f, 1f, 1f);
        private const float StormFoamIntensity = 2.0f;
        private const float StormFoamDepth = 0.15f;
        private const float StormFoamWidth = 0.2f;
        private const float StormWaveHeight = 1.5f;
        private const float StormWaveFrequency = 1.5f;
        private static readonly Color FogBaseColor = new Color(0.6f, 0.7f, 0.75f, 0.9f);
        private static readonly Color FogCellColor = new Color(0.4f, 0.5f, 0.55f, 1f);
        private static readonly Color FogLineColor = new Color(0.9f, 0.9f, 0.9f, 0.5f);
        private const float FogAmbientStrength = 0.7f;
        private const float FogDiffuseStrength = 0.3f;
        private const float FogFoamIntensity = 0.1f;
        private const float FogFoamDepth = 0.9f;

        private const float MinimumFoamWidth = 0.01f;
        private const float MaximumFoamWidth = 0.5f;
        private const float MaximumFoamIntensity = 2f;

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

        private Material _mat;
        private Renderer _rend;
        private LowPolyOcean _lowPolyWater;

        private static readonly int ID_BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ID_SpecColor = Shader.PropertyToID("_SpecColor");
        private static readonly int ID_Shininess = Shader.PropertyToID("_Shininess");
        private static readonly int ID_WaterTex = Shader.PropertyToID("_WaterTex");
        private static readonly int ID_WaterTexTiling = Shader.PropertyToID("_WaterTexTiling");
        private static readonly int ID_WaterTexColor = Shader.PropertyToID("_WaterTexColor");
        private static readonly int ID_LineColor = Shader.PropertyToID("_LineColor");
        private static readonly int ID_CellColor = Shader.PropertyToID("_CellColor");
        private static readonly int ID_AmbientStrength = Shader.PropertyToID("_AmbientStrength");
        private static readonly int ID_DiffuseStrength = Shader.PropertyToID("_DiffuseStrength");
        private static readonly int ID_SpecularStrength = Shader.PropertyToID("_SpecularStrength");
        private static readonly int ID_ShoreTex = Shader.PropertyToID("_ShoreTex");
        private static readonly int ID_InvFadeParemeter = Shader.PropertyToID("_InvFadeParemeter");
        private static readonly int ID_BumpTiling = Shader.PropertyToID("_BumpTiling");
        private static readonly int ID_BumpDirection = Shader.PropertyToID("_BumpDirection");
        private static readonly int ID_Foam = Shader.PropertyToID("_Foam");
        private static readonly int ID_IsInnerAlphaBlendOrColor = Shader.PropertyToID("_isInnerAlphaBlendOrColor");
        private static readonly int ID_FoamDepth = Shader.PropertyToID("_FoamDepth");
        private static readonly int ID_FoamWidth = Shader.PropertyToID("_FoamWidth");
        private static readonly int ID_FoamIntensity = Shader.PropertyToID("_FoamIntensity");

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

        public void ApplyAll()
        {
            if (_mat == null)
            {
                return;
            }

            _mat.SetColor(ID_BaseColor, baseColor);
            _mat.SetColor(ID_SpecColor, specColor);
            _mat.SetFloat(ID_Shininess, shininess);

            if (waterTex != null)
            {
                _mat.SetTexture(ID_WaterTex, waterTex);
            }
            _mat.SetVector(ID_WaterTexTiling, waterTexTiling);
            _mat.SetColor(ID_WaterTexColor, waterTexColor);

            _mat.SetColor(ID_LineColor, lineColor);
            _mat.SetColor(ID_CellColor, cellColor);

            _mat.SetFloat(ID_AmbientStrength, ambientStrength);
            _mat.SetFloat(ID_DiffuseStrength, diffuseStrength);
            _mat.SetFloat(ID_SpecularStrength, specularStrength);

            if (shoreTex != null)
            {
                _mat.SetTexture(ID_ShoreTex, shoreTex);
            }
            _mat.SetVector(ID_InvFadeParemeter, invFadeParameter);
            _mat.SetVector(ID_BumpTiling, bumpTiling);
            _mat.SetVector(ID_BumpDirection, bumpDirection);
            _mat.SetVector(ID_Foam, foam);

            _mat.SetFloat(ID_FoamDepth, foamDepth);
            _mat.SetFloat(ID_FoamWidth, foamWidth);
            _mat.SetFloat(ID_FoamIntensity, foamIntensity);

            _mat.SetFloat(ID_IsInnerAlphaBlendOrColor, isInnerAlphaBlendOrColor);
        }

        public void SetBaseColor(Color c) { baseColor = c; _mat.SetColor(ID_BaseColor, c); }
        public void SetSpecColor(Color c) { specColor = c; _mat.SetColor(ID_SpecColor, c); }
        public void SetShininess(float v) { shininess = v; _mat.SetFloat(ID_Shininess, v); }

        public void SetWaterTexture(Texture2D t) { waterTex = t; _mat.SetTexture(ID_WaterTex, t); }
        public void SetWaterTexTiling(Vector4 v) { waterTexTiling = v; _mat.SetVector(ID_WaterTexTiling, v); }
        public void SetWaterTexColor(Color c) { waterTexColor = c; _mat.SetColor(ID_WaterTexColor, c); }

        public void SetLineColor(Color c) { lineColor = c; _mat.SetColor(ID_LineColor, c); }
        public void SetCellColor(Color c) { cellColor = c; _mat.SetColor(ID_CellColor, c); }

        public void SetAmbientStrength(float v) { ambientStrength = v; _mat.SetFloat(ID_AmbientStrength, v); }
        public void SetDiffuseStrength(float v) { diffuseStrength = v; _mat.SetFloat(ID_DiffuseStrength, v); }
        public void SetSpecularStrength(float v) { specularStrength = v; _mat.SetFloat(ID_SpecularStrength, v); }

        public void SetShoreTexture(Texture2D t) { shoreTex = t; _mat.SetTexture(ID_ShoreTex, t); }
        public void SetInvFadeParameter(Vector4 v) { invFadeParameter = v; _mat.SetVector(ID_InvFadeParemeter, v); }
        public void SetBumpTiling(Vector4 v) { bumpTiling = v; _mat.SetVector(ID_BumpTiling, v); }
        public void SetBumpDirection(Vector4 v) { bumpDirection = v; _mat.SetVector(ID_BumpDirection, v); }
        public void SetFoam(Vector4 v) { foam = v; _mat.SetVector(ID_Foam, v); }

        public void SetFoamDepth(float v) { foamDepth = Mathf.Clamp01(v); _mat.SetFloat(ID_FoamDepth, foamDepth); }
        public void SetFoamWidth(float v) { foamWidth = Mathf.Clamp(v, MinimumFoamWidth, MaximumFoamWidth); _mat.SetFloat(ID_FoamWidth, foamWidth); }
        public void SetFoamIntensity(float v) { foamIntensity = Mathf.Clamp(v, 0f, MaximumFoamIntensity); _mat.SetFloat(ID_FoamIntensity, foamIntensity); }

        public void SetInnerBlendMode(float v) { isInnerAlphaBlendOrColor = v; _mat.SetFloat(ID_IsInnerAlphaBlendOrColor, v); }

        [Header("=== PRESETS ===")]
        [Tooltip("Нажмите, чтобы применить пресет 'Штиль'")]
        public bool applyCalmPreset = false;

        [Tooltip("Нажмите, чтобы применить пресет 'Шторм'")]
        public bool applyStormPreset = false;

        [Tooltip("Нажмите, чтобы применить пресет 'Туман'")]
        public bool applyFogPreset = false;

        private void Update()
        {
            if (applyCalmPreset) { ApplyCalmPreset(); applyCalmPreset = false; }
            if (applyStormPreset) { ApplyStormPreset(); applyStormPreset = false; }
            if (applyFogPreset) { ApplyFogPreset(); applyFogPreset = false; }
        }

        public void ApplyCalmPreset()
        {
            baseColor = CalmBaseColor;
            cellColor = CalmCellColor;
            lineColor = CalmLineColor;
            foamIntensity = CalmFoamIntensity;
            foamDepth = CalmFoamDepth;
            waveHeight = CalmWaveHeight;
            waveFrequency = CalmWaveFrequency;
            ApplyAll();
        }

        public void ApplyStormPreset()
        {
            baseColor = StormBaseColor;
            cellColor = StormCellColor;
            lineColor = StormLineColor;
            foamIntensity = StormFoamIntensity;
            foamDepth = StormFoamDepth;
            foamWidth = StormFoamWidth;
            waveHeight = StormWaveHeight;
            waveFrequency = StormWaveFrequency;
            ApplyAll();
        }

        public void ApplyFogPreset()
        {
            baseColor = FogBaseColor;
            cellColor = FogCellColor;
            lineColor = FogLineColor;
            ambientStrength = FogAmbientStrength;
            diffuseStrength = FogDiffuseStrength;
            foamIntensity = FogFoamIntensity;
            foamDepth = FogFoamDepth;
            ApplyAll();
        }
    }
}