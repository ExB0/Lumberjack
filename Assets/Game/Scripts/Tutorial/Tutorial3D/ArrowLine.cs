using UnityEngine;

namespace Tutorial.Tutorial3D
{
    [RequireComponent(typeof(LineRenderer))]
    public class ArrowLine : MonoBehaviour
    {
        private const float MinimumSurfaceStep = 0.1f;
        private const int MinimumSegmentCount = 2;
        private const int MaximumSegmentCount = 128;
        private const float MinimumCastHeight = 0.1f;
        private const float MinimumCastDepth = 0.1f;
        private const float GradientMidpoint = 0.5f;

        [Header("Откуда рисовать (если пусто — из этой точки)")]
        [SerializeField] private Transform _from;

        [Header("Скорость бега стрелок")]
        [SerializeField] private float scrollSpeed = 2f;

        [Header("Высота линии над землёй")]
        [SerializeField] private float heightOffset = 1f;

        [Header("Следование поверхности")]
        [SerializeField, InspectorName("Учитывать поверхность")] private bool followSurface = true;
        [Tooltip("Выберите только землю и мосты. Триггеры не учитываются.")]
        [SerializeField, InspectorName("Слои поверхности")] private LayerMask surfaceMask = 1 << 3;
        [Tooltip("Меньший шаг точнее повторяет рельеф. Не более 128 отрезков.")]
        [SerializeField, Min(0.1f), InspectorName("Шаг вдоль поверхности")] private float surfaceStep = 0.75f;
        [SerializeField, Min(0.1f), InspectorName("Поиск поверхности сверху")] private float surfaceCastHeight = 50f;
        [SerializeField, Min(0.1f), InspectorName("Глубина поиска поверхности")] private float surfaceCastDepth = 100f;

        [Header("Градиент линии")]
        [Tooltip("Градиент цвета и альфы вдоль стрелки. По умолчанию альфа плавно растёт от 0 до 1 и падает до 0.")]
        [SerializeField] private Gradient lineGradient = CreateDefaultGradient();

        [Tooltip("Количество отрезков для плавного отображения градиента.")]
        [SerializeField, Min(2)] private int gradientSegments = 32;

        private LineRenderer _line;
        private Material _mat;
        private float _uvOffset;
        private Transform _target;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();

            _line.textureMode = LineTextureMode.Tile;
            _line.textureScale = new Vector2(1f, 1f);
            _line.colorGradient = lineGradient;
            _mat = _line.material;
        }

        private void Update()
        {
            if (_target == null)
            {
                Hide();
                return;
            }

            if (!_target.gameObject.activeInHierarchy)
            {
                if (_line != null)
                {
                    _line.positionCount = 0;
                }

                return;
            }

            Draw(_target.position);
        }

        public void SetTarget(Transform target)
        {
            _target = target;

            if (_target == null)
            {
                Hide();
                return;
            }

            Show();
        }

        public void Hide()
        {
            _target = null;
            if (_line != null)
            {
                _line.positionCount = 0;
            }
        }

        public void Show()
        {
            if (_target != null)
            {
                if (gameObject.activeSelf == false)
                {
                    gameObject.SetActive(true);
                }
            }
        }

        private void Draw(Vector3 worldTarget)
        {
            Vector3 start = _from != null ? _from.position : transform.position;
            Vector3 end = worldTarget;

            int segments = Mathf.Max(MinimumSegmentCount, gradientSegments);
            if (followSurface)
            {
                float horizontalDistance = Vector2.Distance(new Vector2(start.x, start.z), new Vector2(end.x, end.z));
                int surfaceSegments = Mathf.CeilToInt(horizontalDistance / Mathf.Max(MinimumSurfaceStep, surfaceStep));
                segments = Mathf.Clamp(Mathf.Max(segments, surfaceSegments), MinimumSegmentCount, MaximumSegmentCount);
            }

            float castTop = Mathf.Max(start.y, end.y) + Mathf.Max(MinimumCastHeight, surfaceCastHeight);
            float castDistance = castTop - Mathf.Min(start.y, end.y) + Mathf.Max(MinimumCastDepth, surfaceCastDepth);
            _line.positionCount = segments + 1;
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                Vector3 point = Vector3.Lerp(start, end, t);
                _line.SetPosition(i, GetSurfacePoint(point, castTop, castDistance));
            }

            _uvOffset += scrollSpeed * Time.deltaTime;
            _mat.mainTextureOffset = new Vector2(-_uvOffset, 0f);
        }

        private Vector3 GetSurfacePoint(Vector3 point, float castTop, float castDistance)
        {
            if (followSurface)
            {
                Vector3 origin = new Vector3(point.x, castTop, point.z);
                if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, castDistance,
                    surfaceMask, QueryTriggerInteraction.Ignore))
                {
                    point.y = hit.point.y;
                }
            }

            // If no surface is found (for example over water), keep the direct-line height.
            point.y += heightOffset;
            return point;
        }

        private static Gradient CreateDefaultGradient()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, GradientMidpoint),
                    new GradientAlphaKey(0f, 1f)
                });
            return gradient;
        }
    }
}
