using UnityEngine;
using UnityEngine.EventSystems;
using DG.Tweening;

namespace UI
{
    public class UIScaleController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("Scale Settings")]
        [SerializeField] private float _hoverScale = 1.1f;

        [SerializeField] private float _animationDuration = 0.2f;

        [SerializeField] private Ease _easeIn = Ease.OutBack;

        [SerializeField] private Ease _easeOut = Ease.OutQuad;

        private Vector3 _defaultScale;
        private Tween _scaleTween;

        private void Awake()
        {
            _defaultScale = transform.localScale;
        }

        private void OnDisable()
        {
            _scaleTween?.Kill();
            transform.localScale = _defaultScale;
        }

        private void OnDestroy()
        {
            _scaleTween?.Kill();
        }

        private void AnimateScale(Vector3 targetScale, Ease ease)
        {
            _scaleTween?.Kill();

            _scaleTween = transform
                .DOScale(targetScale, _animationDuration)
                .SetEase(ease)
                .SetUpdate(true);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            AnimateScale(_defaultScale * _hoverScale, _easeIn);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            AnimateScale(_defaultScale, _easeOut);
        }
    }
}