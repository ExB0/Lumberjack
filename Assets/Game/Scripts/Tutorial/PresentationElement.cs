using Interfaces;
using UnityEngine;

namespace Tutorial
{
    [RequireComponent(typeof(RectTransform))]
    [RequireComponent(typeof(CanvasGroup))]
    public class PresentationElement : MonoBehaviour, IPresentationElement
    {
        private RectTransform _rect;
        private CanvasGroup _group;

        public bool IsActive => gameObject.activeSelf;

        public Vector2 AnchoredPosition => _rect.anchoredPosition;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            _group = GetComponent<CanvasGroup>();
        }

        public void SetAlpha(float alpha)
        {
            if (_group != null)
            {
                _group.alpha = alpha;
            }
        }

        public void SetScale(float scale)
        {
            if (_rect != null)
            {
                _rect.localScale = Vector3.one * scale;
            }
        }

        public void SetPosition(Vector2 anchoredPosition)
        {
            if (_rect != null)
            {
                _rect.anchoredPosition = anchoredPosition;
            }
        }

        public void SetRotation(float zDegrees)
        {
            if (_rect != null)
            {
                _rect.localRotation = Quaternion.Euler(0, 0, zDegrees);
            }
        }

        public void SetActive(bool active) => 
            gameObject.SetActive(active);

        protected static float NormalizedTime(float time, float duration)
        {
            return Mathf.Clamp01(time / duration);
        }
    }
}