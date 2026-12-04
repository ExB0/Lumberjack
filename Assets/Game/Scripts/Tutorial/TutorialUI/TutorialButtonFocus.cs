using UnityEngine;
using UnityEngine.UI;

namespace Tutorial.TutorialUI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class TutorialButtonFocus : MonoBehaviour
    {
        private const int RectCornerCount = 4;

        private readonly Vector3[] _corners = new Vector3[RectCornerCount];

        [SerializeField] private Image _top;
        [SerializeField] private Image _bottom;
        [SerializeField] private Image _left;
        [SerializeField] private Image _right;
        [SerializeField] private Vector2 _padding = new(6f, 6f);

        private RectTransform _target;
        private RectTransform _rectTransform;
        private Canvas _canvas;
        private Canvas _targetCanvas;

        public void Show(RectTransform target)
        {
            if (_top == null || _bottom == null || _left == null || _right == null)
            {
                Debug.LogError("TutorialButtonFocus: assign all four background panels.", this);
                Hide();
                return;
            }

            _rectTransform = (RectTransform)transform;
            _canvas = GetComponentInParent<Canvas>(true);
            _target = target;
            _targetCanvas = target != null ? target.GetComponentInParent<Canvas>(true) : null;

            Refresh();
        }

        public void Hide()
        {
            _target = null;

            SetVisible(false);
        }

        private static Camera CameraFor(Canvas canvas)
        {
            return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        }

        private static void SetPanel(Image image, float x, float y, float width, float height, Rect bounds)
        {
            image.enabled = width > 0f && height > 0f;

            RectTransform rect = image.rectTransform;

            Vector2 position = new(x - bounds.xMin, y - bounds.yMin);
            Vector2 size = new(width, height);

            if (rect.anchoredPosition != position)
            {
                rect.anchoredPosition = position;
            }

            if (rect.sizeDelta != size)
            {
                rect.sizeDelta = size;
            }
        }

        private void LateUpdate()
        {
            if (_rectTransform != null)
            {
                Refresh();
            }
        }

        private void OnDisable() => Hide();

        private void Refresh()
        {
            bool visible = _target != null && _target.gameObject.activeInHierarchy;

            if (!visible)
            {
                SetVisible(false);
                return;
            }

            Camera sourceCamera = CameraFor(_targetCanvas);
            Camera overlayCamera = CameraFor(_canvas);

            _target.GetWorldCorners(_corners);

            Vector2 min = new(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new(float.NegativeInfinity, float.NegativeInfinity);

            foreach (Vector3 corner in _corners)
            {
                Vector2 local;
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(sourceCamera, corner);

                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _rectTransform,
                    screen,
                    overlayCamera,
                    out local))
                {
                    SetVisible(false);
                    return;
                }

                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }

            Rect bounds = _rectTransform.rect;
            min -= _padding;
            max += _padding;
            float x0 = Mathf.Clamp(min.x, bounds.xMin, bounds.xMax);
            float x1 = Mathf.Clamp(max.x, bounds.xMin, bounds.xMax);
            float y0 = Mathf.Clamp(min.y, bounds.yMin, bounds.yMax);
            float y1 = Mathf.Clamp(max.y, bounds.yMin, bounds.yMax);

            SetPanel(_top, bounds.xMin, y1, bounds.width, bounds.yMax - y1, bounds);
            SetPanel(_bottom, bounds.xMin, bounds.yMin, bounds.width, y0 - bounds.yMin, bounds);
            SetPanel(_left, bounds.xMin, y0, x0 - bounds.xMin, y1 - y0, bounds);
            SetPanel(_right, x1, y0, bounds.xMax - x1, y1 - y0, bounds);
        }

        private void SetVisible(bool visible)
        {
            if (_top != null)
            {
                _top.enabled = visible;
            }

            if (_bottom != null)
            {
                _bottom.enabled = visible;
            }

            if (_left != null)
            {
                _left.enabled = visible;
            }

            if (_right != null)
            {
                _right.enabled = visible;
            }
        }
    }
}