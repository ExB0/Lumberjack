using DG.Tweening;
using Interfaces;
using UnityEngine;

namespace UI
{
    public sealed class TouchInstructionDemo : MonoBehaviour, IToggleable
    {
        private const float InitialFingerScale = 1.1f;
        private const float TouchDownDuration = .45f;
        private const float BeforeDragDelay = .05f;
        private const float DragDuration = .85f;
        private const float HoldDuration = .45f;
        private const float ReturnDuration = .6f;
        private const float RepeatDelay = .4f;
        private const float InitialRippleScale = .65f;
        private const float InitialRippleAlpha = .4f;
        private const float FinalRippleScale = 1.25f;
        private const float RippleDuration = 1.4f;
        private static readonly Vector2 s_fingerRestPosition = new(22, -32);
        private static readonly Vector2 s_knobDragPosition = new(28, 24);
        private static readonly Vector2 s_fingerDragPosition = new(50, -8);

        [SerializeField] private RectTransform _knob;
        [SerializeField] private RectTransform _finger;
        [SerializeField] private RectTransform _ripple;
        [SerializeField] private CanvasGroup _rippleGroup;

        private Sequence _demoSequence;

        private void OnEnable()
        {
            _demoSequence?.Kill();
            _knob.anchoredPosition = Vector2.zero;
            _finger.anchoredPosition = s_fingerRestPosition;
            _finger.localScale = Vector3.one * InitialFingerScale;
            _ripple.localScale = Vector3.one * InitialRippleScale;
            _rippleGroup.alpha = InitialRippleAlpha;

            _demoSequence = DOTween.Sequence()
                .Append(_finger.DOScale(Vector3.one, TouchDownDuration).SetEase(Ease.OutQuad))
                .AppendInterval(BeforeDragDelay)
                .Join(_knob.DOAnchorPos(s_knobDragPosition, DragDuration).SetEase(Ease.InOutSine))
                .Join(_finger.DOAnchorPos(s_fingerDragPosition, DragDuration).SetEase(Ease.InOutSine))
                .AppendInterval(HoldDuration)
                .Append(_knob.DOAnchorPos(Vector2.zero, ReturnDuration).SetEase(Ease.OutSine))
                .Join(_finger.DOAnchorPos(s_fingerRestPosition, ReturnDuration).SetEase(Ease.OutSine))
                .AppendInterval(RepeatDelay)
                .SetLoops(-1, LoopType.Restart)
                .SetUpdate(true)
                .SetLink(gameObject);

            _ripple.localScale = Vector3.one * InitialRippleScale;
            _rippleGroup.alpha = InitialRippleAlpha;
            _ripple.DOScale(FinalRippleScale, RippleDuration).SetEase(Ease.Linear).SetLoops(-1,
                LoopType.Restart).SetUpdate(true).SetLink(gameObject);
            _rippleGroup.DOFade(0, RippleDuration).SetEase(Ease.Linear).SetLoops(-1,
                LoopType.Restart).SetUpdate(true).SetLink(gameObject);
        }

        private void OnDisable()
        {
            _demoSequence?.Kill();
            _knob.DOKill();
            _finger.DOKill();
            _ripple.DOKill();
            _rippleGroup.DOKill();
            _knob.anchoredPosition = Vector2.zero;
            _finger.anchoredPosition = s_fingerRestPosition;
            _finger.localScale = Vector3.one;
            _ripple.localScale = Vector3.one;
            _rippleGroup.alpha = 0;
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }
    }
}