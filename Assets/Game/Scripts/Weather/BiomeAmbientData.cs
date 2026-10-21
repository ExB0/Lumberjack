using UnityEngine;

namespace Weather
{
    [RequireComponent(typeof(Collider))]
    public class BiomeAmbientData : MonoBehaviour
    {
        [Header("Настройки биома")]
        [SerializeField] private BiomeType _type;

        [Tooltip("Высота, на которой будут спавниться частицы над игроком")]
        [SerializeField] private float _heightOffset = 12f;
        [SerializeField] private float _rate = 3.5f;

        private TerrainWeather _terrainWeather;
        private Layer[] _layers;

        public Collider ZoneCollider { get; private set; }

        public Layer[] Layers => _layers;

        public BiomeType Type => _type;

        public float HeightOffset => _heightOffset;

        private void Awake()
        {
            ZoneCollider = GetComponent<Collider>();
            _terrainWeather = GetComponentInChildren<TerrainWeather>(true);

            if (_terrainWeather == null)
            {
                Debug.LogError($"{name}: TerrainWeather НЕ найден в дочерних объектах!", this);
                return;
            }

            var systems = _terrainWeather.ParticleSystems;

            if (systems == null || systems.Length == 0)
            {
                Debug.LogWarning($"{name}: В TerrainWeather не найдено ни одной системы частиц!", this);
                return;
            }

            _layers = new Layer[systems.Length];

            for (int i = 0; i < systems.Length; i++)
            {
                var layer = _layers[i];
                layer.SetParticleSystem(systems[i]);
                layer.SetRate(_rate);
                _layers[i] = layer;
            }
        }
    }
}