using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    [RequireComponent(typeof(Image))]
    public class UIOutlineController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float IntensityTolerance = 0.01f;

        [SerializeField] private Color _outlineColor = new (1f, 0.84f, 0f, 1f);
        [SerializeField] private float _outlineWidth = 3f;
        [SerializeField] private float _fadeSpeed = 10f;

        private Image _image;
        private float _currentIntensity;
        private float _targetIntensity;

        private static readonly int OutlineColorID = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineWidthID = Shader.PropertyToID("_OutlineWidth");
        private static readonly int OutlineIntensityID = Shader.PropertyToID("_OutlineIntensity");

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

        public void OnPointerEnter(PointerEventData eventData)
        {
            _targetIntensity = 1f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _targetIntensity = 0f;
        }

        private void ApplyProperties(float intensity)
        {
            if (_image == null || _image.material == null)
            {
                return;
            }

            _image.material.SetColor(OutlineColorID, _outlineColor);
            _image.material.SetFloat(OutlineWidthID, _outlineWidth);
            _image.material.SetFloat(OutlineIntensityID, intensity);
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
    }
}