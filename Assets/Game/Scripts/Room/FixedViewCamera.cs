using UnityEngine;

namespace Room
{
    [RequireComponent(typeof(Camera))]
    public class FixedViewCamera : MonoBehaviour
    {
        public enum LockMode { LockWidth, LockHeight }

        [Header("Ќастройки фиксации")]
        [Tooltip("„то фиксируем: ширину обзора (чтобы не обрезало по бокам) или высоту (чтобы не обрезало сверху/снизу)")]
        [SerializeField] private LockMode _lockMode = LockMode.LockWidth;

        [Tooltip("Ёталонное разрешение, при котором вы настраивали камеру (например, 1920x1080)")]
        [SerializeField] private Vector2 _referenceResolution = new Vector2(1920f, 1080f);

        private Camera _camera;
        private float _baseFOV;
        private float _baseOrthoSize;
        private float _referenceAspect;
        private int _lastScreenWidth;
        private int _lastScreenHeight;

        private void Awake()
        {
            _camera = GetComponent<Camera>();

            _baseFOV = _camera.fieldOfView;
            _baseOrthoSize = _camera.orthographicSize;

            _referenceAspect = _referenceResolution.x / _referenceResolution.y;

            ApplyFix();
        }

        private void Update()
        {
            if (Screen.width != _lastScreenWidth || Screen.height != _lastScreenHeight)
            {
                ApplyFix();
            }
        }

        private void ApplyFix()
        {
            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;

            float currentAspect = (float)Screen.width / Screen.height;

            if (Mathf.Approximately(currentAspect, _referenceAspect))
            {
                ResetToBase();
                return;
            }

            if (_camera.orthographic)
            {
                FixOrthographic(currentAspect);
            }
            else
            {
                FixPerspective(currentAspect);
            }
        }

        private void FixOrthographic(float currentAspect)
        {
            float newSize = _baseOrthoSize;

            if (_lockMode == LockMode.LockWidth)
            {
                float constantWidth = _baseOrthoSize * 2f * _referenceAspect;
                newSize = constantWidth / 2f / currentAspect;
            }
            else if (_lockMode == LockMode.LockHeight)
            {
                newSize = _baseOrthoSize;
            }

            _camera.orthographicSize = newSize;
        }

        private void FixPerspective(float currentAspect)
        {
            float newFOV = _baseFOV;

            if (_lockMode == LockMode.LockWidth)
            {
                float baseHorizontalFOV = 2f * Mathf.Atan(Mathf.Tan(_baseFOV * 0.5f * Mathf.Deg2Rad) * _referenceAspect) * Mathf.Rad2Deg;

                newFOV = 2f * Mathf.Atan(Mathf.Tan(baseHorizontalFOV * 0.5f * Mathf.Deg2Rad) / currentAspect) * Mathf.Rad2Deg;
            }
            else if (_lockMode == LockMode.LockHeight)
            {
                newFOV = _baseFOV;
            }

            _camera.fieldOfView = newFOV;
        }

        private void ResetToBase()
        {
            if (_camera.orthographic)
            {
                _camera.orthographicSize = _baseOrthoSize;
            }
            else
            {
                _camera.fieldOfView = _baseFOV;
            }
        }
    }
}
