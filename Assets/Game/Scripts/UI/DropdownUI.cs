using DG.Tweening;
using UnityEngine;

namespace UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public class DropdownUI : MonoBehaviour
    {
        private const float ExitMovementDurationFraction = 0.8f;
        private const float FadeDurationFraction = 0.6f;

        [SerializeField] private float _duration = 0.35f;
        [SerializeField] private float _offsetY = 150f;
        [SerializeField] private Ease _easeType = Ease.OutBack;
        [SerializeField] private float _delay = 0f;
        [SerializeField] private bool _showOnStart = false;

        private CanvasGroup _canvasGroup;
        private RectTransform _rectTransform;
        private Vector2 _initialPos;
        private bool _isShown;
        private Tween _currentTween;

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

            _rectTransform.anchoredPosition = _initialPos + (Vector2.up * _offsetY);
            _canvasGroup.alpha = 0f;

            _currentTween = DOTween.Sequence().SetDelay(_delay)
                .Append(_rectTransform.DOAnchorPos(_initialPos, _duration).SetEase(_easeType))
                .Join(_canvasGroup.DOFade(1f, _duration * FadeDurationFraction).SetEase(Ease.OutQuad)).SetUpdate(true);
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

            _currentTween = DOTween.Sequence().Append(
                _rectTransform.DOAnchorPos(
                    _initialPos + (Vector2.up * _offsetY),
                    _duration * ExitMovementDurationFraction).SetEase(Ease.InBack))
                .Join(_canvasGroup.DOFade(0f, _duration * FadeDurationFraction).SetEase(Ease.InQuad)).SetUpdate(true);
        }

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            _rectTransform = GetComponent<RectTransform>();
            _initialPos = _rectTransform.anchoredPosition;

            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
            _rectTransform.anchoredPosition = _initialPos + (Vector2.up * _offsetY);
        }

        private void OnEnable()
        {
            Hide();

            if (_showOnStart)
            {
                Show();
            }
        }

        private void OnDestroy()
        {
            KillTween();
        }

        private void KillTween()
        {
            _currentTween?.Kill();
            _currentTween = null;
        }
    }
}