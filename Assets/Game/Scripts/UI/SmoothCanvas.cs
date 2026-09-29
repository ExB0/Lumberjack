using UnityEngine;
using DG.Tweening;

namespace UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public class SmoothCanvas : MonoBehaviour
    {
        [Header("Настройки анимации")]
        [SerializeField] private float _fadeDuration = 0.3f;
        [SerializeField] private Ease _showEase = Ease.OutQuad;
        [SerializeField] private Ease _hideEase = Ease.InQuad;
        [SerializeField] private bool _useUnscaledTime = true;
        [SerializeField] private bool _disableOnHide = true;

        private CanvasGroup _canvasGroup;
        private Tween _fadeTween;

        public bool IsVisible { get; private set; }

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();

            if (gameObject.activeSelf == false)
                _canvasGroup.alpha = 0f;
        }

        private void OnDisable() => KillTween();

        private void OnDestroy() => KillTween();

        public void Show() => 
            Show(_fadeDuration);
        public void Hide() => 
            Hide(_fadeDuration);

        public void ShowImmediate() => 
            SetImmediate(visible: true);
        public void HideImmediate() => 
            SetImmediate(visible: false);

        private void Show(float duration)
        {
            KillTween();

            TurnOn();
            IsVisible = true;

            SetInteraction(false);

            _fadeTween = _canvasGroup
                .DOFade(1f, duration)
                .SetEase(_showEase)
                .SetUpdate(_useUnscaledTime)
                .OnComplete(() => 
                SetInteraction(true));
        }

        private void Hide(float duration)
        {
            KillTween();

            IsVisible = false;
            SetInteraction(false);

            if (gameObject.activeSelf == false)
                TurnOn();

            _fadeTween = _canvasGroup
                .DOFade(0f, duration)
                .SetEase(_hideEase)
                .SetUpdate(_useUnscaledTime)
                .OnComplete(DisableIfNeeded);
        }

        private void SetImmediate(bool visible)
        {
            KillTween();

            if (visible)
                TurnOn();

            _canvasGroup.alpha = visible ? 1f : 0f;
            SetInteraction(visible);
            IsVisible = visible;

            if (visible == false)
                DisableIfNeeded();
        }

        private void KillTween()
        {
            _fadeTween?.Kill();
            _fadeTween = null;
        }

        private void SetInteraction(bool enabled)
        {
            _canvasGroup.interactable = enabled;
            _canvasGroup.blocksRaycasts = enabled;
        }

        private void DisableIfNeeded()
        {
            if (_disableOnHide)
                TurnOff();
        }

        private void TurnOn()
        {
            gameObject.SetActive(true);
        }

        private void TurnOff()
        {
            gameObject.SetActive(false);
        }
    }
}