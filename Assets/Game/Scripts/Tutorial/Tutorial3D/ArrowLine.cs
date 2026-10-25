using UnityEngine;

namespace Tutorial.Tutorial3D
{
    [RequireComponent(typeof(LineRenderer))]
    public class ArrowLine : MonoBehaviour
    {
        [Header("Откуда рисовать (если пусто — из этой точки)")]
        [SerializeField] private Transform _from;

        [Header("Скорость бега стрелок")]
        [SerializeField] private float scrollSpeed = 2f;

        [Header("Высота линии над землёй")]
        [SerializeField] private float heightOffset = 1f;

        [Header("Градиент линии")]
        [Tooltip("Градиент цвета и альфы вдоль стрелки. По умолчанию альфа плавно растёт от 0 до 1 и падает до 0.")]
        [SerializeField] private Gradient lineGradient = CreateDefaultGradient();

        [Tooltip("Количество отрезков для плавного отображения градиента.")]
        [SerializeField, Min(2)] private int gradientSegments = 32;

        private LineRenderer line;
        private Material mat;
        private float uvOffset;
        private Transform _target;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();

            line.textureMode = LineTextureMode.Tile;
            line.textureScale = new Vector2(1f, 1f);
            line.colorGradient = lineGradient;
            mat = line.material;
        }

        private void Update()
        {
            if (_target == null || !_target.gameObject.activeInHierarchy)
            {
                Hide();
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
            if (line != null)
                line.positionCount = 0;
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
            start.y += heightOffset;
            end.y += heightOffset;

            int segments = Mathf.Max(2, gradientSegments);
            line.positionCount = segments + 1;
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                line.SetPosition(i, Vector3.Lerp(start, end, t));
            }

            uvOffset += scrollSpeed * Time.deltaTime;
            mat.mainTextureOffset = new Vector2(-uvOffset, 0f);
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
                    new GradientAlphaKey(1f, 0.5f),
                    new GradientAlphaKey(0f, 1f)
                });
            return gradient;
        }
    }
}
