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

        private LineRenderer line;
        private Material mat;
        private float uvOffset;
        private Transform _target;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();

            line.textureMode = LineTextureMode.Tile;
            line.textureScale = new Vector2(1f, 1f);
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

            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);

            uvOffset += scrollSpeed * Time.deltaTime;
            mat.mainTextureOffset = new Vector2(-uvOffset, 0f);
        }
    }
}