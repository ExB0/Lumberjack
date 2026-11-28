using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace UI.LanguageSelection
{
    [RequireComponent(typeof(Toggle))]
    public class ToggleScaleEffect : MonoBehaviour
    {
        [Header("Масштабы")]
        [SerializeField] private float _normalScale = 1f;

        [SerializeField] private float _selectedScale = 1.15f;

        [Header("Анимация")]
        [SerializeField] private float _duration = 0.2f;

        [SerializeField] private Ease _selectEase = Ease.OutBack;

        [SerializeField] private Ease _deselectEase = Ease.OutQuad;

        private Toggle _toggle;
        private Tween _scaleTween;

        private void Awake()
        {
            _toggle = GetComponent<Toggle>();

            _toggle.onValueChanged.AddListener(OnValueChanged);

            transform.localScale = Vector3.one * (_toggle.isOn ? _selectedScale : _normalScale);
        }

        private void OnDestroy()
        {
            _toggle.onValueChanged.RemoveListener(OnValueChanged);
            _scaleTween?.Kill();
        }

        private float GetTargetScale(bool isOn)
        {
            return isOn ? _selectedScale : _normalScale;
        }

        private Ease GetEase(bool isOn)
        {
            return isOn ? _selectEase : _deselectEase;
        }

        private void OnValueChanged(bool isOn)
        {
            _scaleTween?.Kill();

            _scaleTween = transform
                .DOScale(GetTargetScale(isOn), _duration)
                .SetEase(GetEase(isOn))
                .SetUpdate(true);
        }
    }
}