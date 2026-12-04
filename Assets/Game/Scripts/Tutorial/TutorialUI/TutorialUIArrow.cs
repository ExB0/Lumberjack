using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Tutorial.TutorialUI
{
    public class TutorialUIArrow : MonoBehaviour
    {
        [SerializeField] private Vector2 _targetOffset;
        [SerializeField]
        [Min(0f)]
        private float _pulseDistance;
        [SerializeField]
        [Min(0.01f)]
        private float _pulseSpeed = 2f;

        private RectTransform _rectTransform;
        private RectTransform _pivot;
        private Graphic[] _graphics;
        private Coroutine _positioning;
        private RectTransform _target;

        public void SetTarget(RectTransform target)
        {
            _target = target;

            Initialize();
            StopPositioning();

            if (_rectTransform == null || target == null)
            {
                SetVisible(false);
                return;
            }

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            ResumePositioning();
        }

        public void Hide()
        {
            _target = null;

            StopPositioning();
            SetVisible(false);
        }

        private void Awake()
        {
            Initialize();
        }

        private void OnEnable()
        {
            ResumePositioning();
        }

        private void OnDisable()
        {
            StopPositioning();
            SetVisible(false);
        }

        private void ResumePositioning()
        {
            if (!isActiveAndEnabled || _target == null || _positioning != null)
            {
                return;
            }

            Initialize();
            SetVisible(_target.gameObject.activeInHierarchy);

            _positioning = StartCoroutine(PositionAt(_target));
        }

        private IEnumerator PositionAt(RectTransform target)
        {
            yield return null;

            if (target == null)
            {
                _positioning = null;
                SetVisible(false);

                yield break;
            }

            LayoutGroup layout = target.GetComponentInParent<LayoutGroup>();

            if (layout != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(layout.transform as RectTransform);
            }

            Canvas.ForceUpdateCanvases();

            if (target == null)
            {
                _positioning = null;

                SetVisible(false);

                yield break;
            }

            while (target != null)
            {
                bool visible = target.gameObject.activeInHierarchy;

                SetVisible(visible);

                if (!visible)
                {
                    yield return null;
                    continue;
                }

                float pulse = _pulseDistance * (
                    0.5f + (0.5f * Mathf.Sin(Time.unscaledTime * _pulseSpeed * Mathf.PI * 2f)));
                Vector3 destination = target.TransformPoint(target.rect.center + _targetOffset);
                destination -= _rectTransform.TransformVector(Vector3.right * pulse);
                _rectTransform.position += destination - _pivot.position;

                yield return null;
            }

            SetVisible(false);

            _positioning = null;
        }

        private void Initialize()
        {
            if (_rectTransform != null)
            {
                return;
            }

            _rectTransform = transform as RectTransform;

            if (_rectTransform == null)
            {
                return;
            }

            _pivot = _rectTransform.childCount > 0 ? _rectTransform.GetChild(0) as RectTransform : _rectTransform;

            if (_pivot == null)
            {
                _pivot = _rectTransform;
            }

            _graphics = _rectTransform.GetComponentsInChildren<Graphic>(true);
        }

        private void SetVisible(bool visible)
        {
            if (_graphics == null)
            {
                Initialize();
            }

            if (_graphics == null)
            {
                return;
            }

            foreach (Graphic graphic in _graphics)
            {
                if (graphic != null)
                {
                    graphic.enabled = visible;
                }
            }
        }

        private void StopPositioning()
        {
            if (_positioning == null)
            {
                return;
            }

            StopCoroutine(_positioning);

            _positioning = null;
        }
    }
}