using DG.Tweening;
using UnityEngine;

namespace UI
{
    [RequireComponent(typeof(RectTransform))]
    public class UIEnterAnimation : MonoBehaviour
    {
        public enum EnterSide
        {
            Left,
            Right,
            Top,
            Bottom
        }

        [Header("Настройки появления")]
        [SerializeField] private EnterSide _enterFrom = EnterSide.Left;
        [SerializeField] private float _duration = 0.6f;
        [SerializeField] private float _delay = 0f;
        [SerializeField] private Ease _easeType = Ease.OutBack;

        [Header("Поведение")]
        [Tooltip("Запускать анимацию автоматически при старте?")]
        [SerializeField] private bool _playOnStart = true;

        private RectTransform _rectTransform;
        private Canvas _canvas;
        private Vector2 _originalPosition;
        private Vector2 _offscreenPosition;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();

            _canvas = GetComponentInParent<Canvas>();
            if (_canvas == null)
            {
                Debug.LogError($"[{name}] Не удалось найти Canvas в родителях!", this);
            }

            _originalPosition = _rectTransform.anchoredPosition;
        }

        private void OnEnable()
        {
            if (_playOnStart)
            {
                Play();
            }
        }

        public void Play()
        {
            if (_canvas == null)
            {
                return;
            }

            _rectTransform.anchoredPosition = CalculateOffscreenPosition();

            _rectTransform.DOKill();

            _rectTransform.DOAnchorPos(_originalPosition, _duration)
                .SetDelay(_delay)
                .SetEase(_easeType)
                .SetUpdate(true); // true, если анимация должна работать при Time.timeScale = 0
        }

        public void SetDirection(EnterSide newSide)
        {
            _enterFrom = newSide;
        }

        private Vector2 CalculateOffscreenPosition()
        {
            Rect canvasRect = _canvas.GetComponent<RectTransform>().rect;

            float elementWidth = _rectTransform.rect.width;
            float elementHeight = _rectTransform.rect.height;

            Vector2 offscreenPos = _originalPosition;

            switch (_enterFrom)
            {
                case EnterSide.Left:
                    offscreenPos.x -= (canvasRect.width + elementWidth);
                    break;
                case EnterSide.Right:
                    offscreenPos.x += (canvasRect.width + elementWidth);
                    break;
                case EnterSide.Top:
                    offscreenPos.y += (canvasRect.height + elementHeight);
                    break;
                case EnterSide.Bottom:
                    offscreenPos.y -= (canvasRect.height + elementHeight);
                    break;
            }

            return offscreenPos;
        }
    }
}
