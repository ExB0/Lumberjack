using DG.Tweening;
using Interfaces;
using UnityEngine;

namespace UI
{
    public sealed class TouchInstructionDemo : MonoBehaviour, IToggleable
    {
        [SerializeField] private RectTransform _knob;
        [SerializeField] private RectTransform _finger;
        [SerializeField] private RectTransform _ripple;
        [SerializeField] private CanvasGroup _rippleGroup;

        private Sequence _demoSequence;

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        private void OnEnable()
        {
            _demoSequence?.Kill();
            _knob.anchoredPosition = Vector2.zero;
            _finger.anchoredPosition = new Vector2(22, -32);
            _finger.localScale = Vector3.one * 1.1f;
            _ripple.localScale = Vector3.one * .65f;
            _rippleGroup.alpha = .4f;

            _demoSequence = DOTween.Sequence()
                .Append(_finger.DOScale(Vector3.one, .45f).SetEase(Ease.OutQuad))
                .AppendInterval(.05f)
                .Join(_knob.DOAnchorPos(new Vector2(28, 24), .85f).SetEase(Ease.InOutSine))
                .Join(_finger.DOAnchorPos(new Vector2(50, -8), .85f).SetEase(Ease.InOutSine))
                .AppendInterval(.45f)
                .Append(_knob.DOAnchorPos(Vector2.zero, .6f).SetEase(Ease.OutSine))
                .Join(_finger.DOAnchorPos(new Vector2(22, -32), .6f).SetEase(Ease.OutSine))
                .AppendInterval(.4f)
                .SetLoops(-1, LoopType.Restart)
                .SetUpdate(true)
                .SetLink(gameObject);

            _ripple.localScale = Vector3.one * .65f;
            _rippleGroup.alpha = .4f;
            _ripple.DOScale(1.25f, 1.4f).SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetUpdate(true).SetLink(gameObject);
            _rippleGroup.DOFade(0, 1.4f).SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetUpdate(true).SetLink(gameObject);
        }

        private void OnDisable()
        {
            _demoSequence?.Kill();
            _knob.DOKill();
            _finger.DOKill();
            _ripple.DOKill();
            _rippleGroup.DOKill();
            _knob.anchoredPosition = Vector2.zero;
            _finger.anchoredPosition = new Vector2(22, -32);
            _finger.localScale = Vector3.one;
            _ripple.localScale = Vector3.one;
            _rippleGroup.alpha = 0;
        }
    }
}
