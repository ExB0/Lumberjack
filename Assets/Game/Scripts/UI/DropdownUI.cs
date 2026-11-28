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

        private CanvasGroup canvasGroup;
        private RectTransform rectTransform;
        private Vector2 initialPos;
        private bool isShown;
        private Tween currentTween;

        private void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            rectTransform = GetComponent<RectTransform>();
            initialPos = rectTransform.anchoredPosition;

            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            rectTransform.anchoredPosition = initialPos + Vector2.up * offsetY;
        }

        private void OnEnable()
        {
            Hide();

            if (showOnStart)
            {
                Show();
            }
        }

        public void Show()
        {
            if (isShown)
            {
                return;
            }
            isShown = true;

            KillTween();

            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;

            // Стартовая позиция — выше на offsetY
            rectTransform.anchoredPosition = initialPos + Vector2.up * offsetY;
            canvasGroup.alpha = 0f;

            // Падение вниз + появление
            currentTween = DOTween.Sequence()
                .SetDelay(delay)
                .Append(rectTransform.DOAnchorPos(initialPos, duration).SetEase(easeType))
                .Join(canvasGroup.DOFade(1f, duration * FadeDurationFraction).SetEase(Ease.OutQuad))
                .SetUpdate(true); // true = работает при timeScale = 0
        }

        public void Hide()
        {
            if (!isShown)
            {
                return;
            }
            isShown = false;

            KillTween();

            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            currentTween = DOTween.Sequence()
                .Append(rectTransform.DOAnchorPos(initialPos + Vector2.up * offsetY, duration * ExitMovementDurationFraction)
                    .SetEase(Ease.InBack))
                .Join(canvasGroup.DOFade(0f, duration * FadeDurationFraction).SetEase(Ease.InQuad))
                .SetUpdate(true);
        }

        public void Toggle()
        {
            if (isShown)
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
            currentTween?.Kill();
            currentTween = null;
        }

        private void OnDestroy()
        {
            KillTween();
        }
    }
}
