using UnityEngine;
using DG.Tweening;
using System;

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
            {
                _canvasGroup.alpha = 0f;
            }
        }

        private void OnDisable() =>
            KillTween();

        private void OnDestroy() =>
            KillTween();

        public void Show() => 
            Show(_fadeDuration, null);

        public void Hide() => 
            Hide(_fadeDuration, null);

        public void Hide(Action onComplete) => 
            Hide(_fadeDuration, onComplete);

        public void ShowImmediate() => 
            SetImmediate(visible: true);

        private void Show(float duration, Action onComplete)
        {
            KillTween();

            TurnOn();
            IsVisible = true;

            SetInteraction(true);
            _fadeTween = _canvasGroup
                .DOFade(1f, duration)
                .SetEase(_showEase)
                .SetUpdate(_useUnscaledTime)
                .OnComplete(() =>
                {
                    SetInteraction(true);
                    onComplete?.Invoke();
                });
        }

        private void Hide(float duration, Action onComplete)
        {
            KillTween();

            IsVisible = false;
            SetInteraction(false);

            if (gameObject.activeSelf == false)
            {
                TurnOn();
            }

            _fadeTween = _canvasGroup
                .DOFade(0f, duration)
                .SetEase(_hideEase)
                .SetUpdate(_useUnscaledTime)
                .OnComplete(() =>
                {
                    DisableIfNeeded();
                    onComplete?.Invoke();
                });
        }

        private void SetImmediate(bool visible)
        {
            KillTween();

            if (visible)
            {
                TurnOn();
            }

            _canvasGroup.alpha = visible ? 1f : 0f;
            SetInteraction(visible);
            IsVisible = visible;

            if (visible == false)
            {
                DisableIfNeeded();
            }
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
            {
                TurnOff();
            }
        }

        private void TurnOn() =>
            gameObject.SetActive(true);

        private void TurnOff() =>
            gameObject.SetActive(false);
    }
}