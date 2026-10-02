using UnityEngine;

namespace Tutorial
{
    [RequireComponent(typeof(RectTransform))]
    public class TutorialArrow : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private Canvas _canvas;
        [SerializeField, Min(0f)] private float _targetOffset = 90f;
        [SerializeField, Min(0f)] private float _edgePadding = 48f;

        private RectTransform _rectTransform;
        private Transform _target;
        private RectTransform _canvasRect;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();

            if (_camera == null)
                _camera = Camera.main;

            if (_canvas != null)
                _canvasRect = _canvas.transform as RectTransform;

        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                Hide();
                return;
            }

            if (_camera == null)
                _camera = Camera.main;

            if (_camera == null)
                return;

            Vector3 screenPoint = _camera.WorldToScreenPoint(_target.position);
            Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 direction = (Vector2)screenPoint - screenCenter;

            if (screenPoint.z < 0f)
                direction = -direction;

            if (direction.sqrMagnitude < 0.001f)
                direction = Vector2.up;
            else
                direction.Normalize();

            bool isOnScreen = screenPoint.z > 0f &&
                              screenPoint.x >= 0f && screenPoint.x <= Screen.width &&
                              screenPoint.y >= 0f && screenPoint.y <= Screen.height;

            Vector2 arrowScreenPosition = isOnScreen
                ? (Vector2)screenPoint - direction * _targetOffset
                : GetEdgePosition(screenCenter, direction);

            PlaceOnCanvas(arrowScreenPosition);

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            _rectTransform.rotation = Quaternion.Euler(0f, 0f, angle);

            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
        }

        public void SetTarget(Transform target)
        {
            _target = target;
            gameObject.SetActive(target != null);
        }

        public void Hide()
        {
            _target = null;
            gameObject.SetActive(false);
        }

        private Vector2 GetEdgePosition(Vector2 center, Vector2 direction)
        {
            Rect safeArea = Screen.safeArea;
            float minX = safeArea.xMin + _edgePadding;
            float maxX = safeArea.xMax - _edgePadding;
            float minY = safeArea.yMin + _edgePadding;
            float maxY = safeArea.yMax - _edgePadding;

            float distanceX = direction.x > 0f
                ? (maxX - center.x) / direction.x
                : direction.x < 0f ? (minX - center.x) / direction.x : float.PositiveInfinity;
            float distanceY = direction.y > 0f
                ? (maxY - center.y) / direction.y
                : direction.y < 0f ? (minY - center.y) / direction.y : float.PositiveInfinity;

            float distance = Mathf.Min(distanceX, distanceY);
            return center + direction * Mathf.Max(0f, distance);
        }

        private void PlaceOnCanvas(Vector2 screenPosition)
        {
            if (_canvas == null || _canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                _rectTransform.position = screenPosition;
                return;
            }

            Camera eventCamera = _canvas.worldCamera != null ? _canvas.worldCamera : _camera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _canvasRect, screenPosition, eventCamera, out Vector2 localPoint))
            {
                _rectTransform.anchoredPosition = localPoint;
            }
        }
    }
}


