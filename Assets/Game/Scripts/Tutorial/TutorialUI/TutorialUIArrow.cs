using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Tutorial.TutorialUI
{
    public class TutorialUIArrow : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private RectTransform _pivot;
        private Graphic[] _graphics;
        private Coroutine _positioning;

        private void Awake()
        {
            Initialize();
        }

        public void SetTarget(RectTransform target)
        {
            Initialize();
            StopPositioning();

            if (_rectTransform == null || target == null || !target.gameObject.activeInHierarchy)
            {
                SetVisible(false);
                return;
            }

            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            if (!isActiveAndEnabled)
                return;

            SetVisible(true);
            _positioning = StartCoroutine(PositionAt(target));
        }

        public void Hide()
        {
            StopPositioning();
            SetVisible(false);
        }

        private IEnumerator PositionAt(RectTransform target)
        {
            yield return null;

            if (target == null || !target.gameObject.activeInHierarchy)
            {
                _positioning = null;
                SetVisible(false);
                yield break;
            }

            LayoutGroup layout = target.GetComponentInParent<LayoutGroup>();
            if (layout != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(layout.transform as RectTransform);

            Canvas.ForceUpdateCanvases();

            if (target == null || !target.gameObject.activeInHierarchy)
            {
                _positioning = null;
                SetVisible(false);
                yield break;
            }

            _rectTransform.position += target.TransformPoint(target.rect.center) - _pivot.position;
            _positioning = null;
        }

        private void Initialize()
        {
            if (_rectTransform != null)
                return;

            _rectTransform = transform as RectTransform;
            if (_rectTransform == null)
                return;

            _pivot = _rectTransform.childCount > 0
                ? _rectTransform.GetChild(0) as RectTransform
                : _rectTransform;

            if (_pivot == null)
                _pivot = _rectTransform;

            _graphics = _rectTransform.GetComponentsInChildren<Graphic>(true);
        }

        private void SetVisible(bool visible)
        {
            if (_graphics == null)
                Initialize();

            if (_graphics == null)
                return;

            foreach (Graphic graphic in _graphics)
            {
                if (graphic != null)
                    graphic.enabled = visible;
            }
        }

        private void StopPositioning()
        {
            if (_positioning == null)
                return;

            StopCoroutine(_positioning);
            _positioning = null;
        }
    }
}
