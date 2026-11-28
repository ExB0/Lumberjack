using UnityEngine;

namespace Animations
{
    public class BillboardToCamera : MonoBehaviour
    {
        private enum BillboardMode
        {
            Full,
            YAxisOnly
        }

        [Header("Mode")]
        [SerializeField] private BillboardMode _mode = BillboardMode.Full;

        [Tooltip("Инвертировать направление взгляда (если спрайт смотрит не вперёд)")]
        [SerializeField] private bool _invertForward = false;

        [Header("Smoothing")]
        [Tooltip("0 = мгновенный поворот, больше = плавнее")]
        [SerializeField, Min(0f)] private float _smoothSpeed = 0f;

        [Tooltip("Обновлять в LateUpdate (рекомендуется для камеры)")]
        [SerializeField] private bool _useLateUpdate = true;

        private Transform _cameraTransform;
        private Camera _targetCamera;

        private void Awake()
        {
            ResolveCamera();
        }

        private void OnEnable()
        {
            ResolveCamera();
        }

        private void Update()
        {
            if (!_useLateUpdate)
            {
                UpdateRotation();
            }
        }

        private void LateUpdate()
        {
            if (_useLateUpdate)
            {
                UpdateRotation();
            }
        }

        private void ResolveCamera()
        {
            if (_targetCamera == null)
            {
                _targetCamera = Camera.main;
            }

            _cameraTransform = _targetCamera != null ? _targetCamera.transform : null;
        }

        private void UpdateRotation()
        {
            if (_cameraTransform == null)
            {
                return;
            }

            Vector3 forward = _cameraTransform.forward;

            if (_invertForward)
            {
                forward = -forward;
            }

            Quaternion targetRotation = _mode == BillboardMode.Full
                ? Quaternion.LookRotation(forward, _cameraTransform.up)
                : Quaternion.LookRotation(new Vector3(forward.x, 0f, forward.z), Vector3.up);

            transform.rotation = _smoothSpeed <= 0f
                ? targetRotation
                : Quaternion.Slerp(transform.rotation, targetRotation, 1f - Mathf.Exp(-_smoothSpeed * Time.deltaTime));
        }
    }
}