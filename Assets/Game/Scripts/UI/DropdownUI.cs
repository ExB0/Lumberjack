using UnityEngine;
using DG.Tweening;

namespace UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public class DropdownUI : MonoBehaviour
    {
        private const float ExitMovementDurationFraction = 0.8f;
        private const float FadeDurationFraction = 0.6f;

        [Header("Настройки анимации")]
        [Tooltip("Длительность анимации в секундах")]
        [SerializeField] private float duration = 0.35f;

        [Tooltip("Насколько высоко UI поднимается перед выпадением (px)")]
        [SerializeField] private float offsetY = 150f;

        [Tooltip("Кривая анимации")]
        [SerializeField] private Ease easeType = Ease.OutBack;

        [Tooltip("Задержка перед появлением")]
        [SerializeField] private float delay = 0f;

        [Header("Автозапуск")]
        [Tooltip("Показывать при старте?")]
        [SerializeField] private bool showOnStart = false;

        private CanvasGroup _canvasGroup;
        private RectTransform _rectTransform;
        private Vector2 _initialPos;
        private bool _isShown;
        private Tween _currentTween;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _rectTransform = GetComponent<RectTransform>();
            _initialPos = _rectTransform.anchoredPosition;

            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
            _rectTransform.anchoredPosition = _initialPos + Vector2.up * offsetY;
        }

        private void OnEnable()
        {
            Hide();

            if (showOnStart)
            {
                Show();
            }
        }

        private void OnDestroy()
        {
            KillTween();
        }

        public void Show()
        {
            if (_isShown)
            {
                return;
            }
            _isShown = true;

            KillTween();

            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = true;

            // Стартовая позиция — выше на offsetY
            _rectTransform.anchoredPosition = _initialPos + Vector2.up * offsetY;
            _canvasGroup.alpha = 0f;

            // Падение вниз + появление
            _currentTween = DOTween.Sequence()
                .SetDelay(delay)
                .Append(_rectTransform.DOAnchorPos(_initialPos, duration).SetEase(easeType))
                .Join(_canvasGroup.DOFade(1f, duration * FadeDurationFraction).SetEase(Ease.OutQuad))
                .SetUpdate(true); // true = работает при timeScale = 0
        }

        public void Hide()
        {
            if (!_isShown)
            {
                return;
            }
            _isShown = false;

            KillTween();

            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;

            _currentTween = DOTween.Sequence()
                .Append(_rectTransform.DOAnchorPos(_initialPos + Vector2.up * offsetY, duration * ExitMovementDurationFraction)
                    .SetEase(Ease.InBack))
                .Join(_canvasGroup.DOFade(0f, duration * FadeDurationFraction).SetEase(Ease.InQuad))
                .SetUpdate(true);
        }

        public void Toggle()
        {
            if (_isShown)
            {
                Hide();
            }
            else
            {
                Show();
            }
        }

        private void KillTween()
        {
            _currentTween?.Kill();
            _currentTween = null;
        }
    }
}
