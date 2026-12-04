using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    [RequireComponent(typeof(Image))]
    public class UIOutlineController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float IntensityTolerance = 0.01f;
        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
        private static readonly int OutlineIntensityId = Shader.PropertyToID("_OutlineIntensity");

        [SerializeField] private Color _outlineColor = new(1f, 0.84f, 0f, 1f);
        [SerializeField] private float _outlineWidth = 3f;
        [SerializeField] private float _fadeSpeed = 10f;

        private Image _image;
        private float _currentIntensity;
        private float _targetIntensity;

        public void OnPointerEnter(PointerEventData eventData)
        {
            _targetIntensity = 1f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _targetIntensity = 0f;
        }

        private void Awake()
        {
            _image = GetComponent<Image>();

            if (_image == null)
            {
                Debug.LogError($"[{nameof(UIOutlineController)}] Image component is missing.", this);
                return;
            }

            ApplyProperties(0f);
        }

        private void Update()
        {
            if (_image == null)
            {
                return;
            }

            if (Mathf.Approximately(_currentIntensity, _targetIntensity))
            {
                return;
            }

            _currentIntensity = Mathf.Lerp(_currentIntensity, _targetIntensity, Time.deltaTime * _fadeSpeed);

            if (Mathf.Abs(_currentIntensity - _targetIntensity) <= IntensityTolerance)
            {
                _currentIntensity = _targetIntensity;
            }

            ApplyProperties(_currentIntensity);
        }

        private void OnValidate()
        {
            if (_image == null)
            {
                _image = GetComponent<Image>();
            }

            if (_image == null)
            {
                return;
            }

            ApplyProperties(_currentIntensity);
        }

        private void ApplyProperties(float intensity)
        {
            if (_image == null || _image.material == null)
            {
                return;
            }

            _image.material.SetColor(OutlineColorId, _outlineColor);
            _image.material.SetFloat(OutlineWidthId, _outlineWidth);
            _image.material.SetFloat(OutlineIntensityId, intensity);
        }
    }
}