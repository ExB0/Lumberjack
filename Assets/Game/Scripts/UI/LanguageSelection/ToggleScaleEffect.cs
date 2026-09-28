using UnityEngine;
using UnityEngine.UI;

namespace UI.LanguageSelection
{
    [RequireComponent(typeof(Toggle))]
    public class ToggleScaleEffect : MonoBehaviour
    {
        [Header("Масштабы")]
        [SerializeField] private float _normalScale = 1f;
        [SerializeField] private float _selectedScale = 1.15f;

        [Header("Плавность")]
        [Tooltip("0 = мгновенно, 1 = без анимации, >1 = быстрее")]
        [SerializeField] private float _lerpSpeed = 10f;

        private Toggle _toggle;
        private Vector3 _targetScale;

        private void Awake()
        {
            _toggle = GetComponent<Toggle>();

            _targetScale = Vector3.one * _normalScale;

            _toggle.onValueChanged.AddListener(OnValueChanged);

            OnValueChanged(_toggle.isOn);
        }

        private void OnValueChanged(bool isOn)
        {
            _targetScale = Vector3.one * (isOn ? _selectedScale : _normalScale);
        }

        private void Update()
        {
            transform.localScale = Vector3.Lerp(
                transform.localScale,
                _targetScale,
                Time.unscaledDeltaTime * _lerpSpeed);
        }

        private void OnDestroy()
        {
            _toggle.onValueChanged.RemoveListener(OnValueChanged);
        }
    }
}