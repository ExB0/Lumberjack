using UnityEngine;
using DG.Tweening;

namespace Animations
{
    public class WindmillPropeller : MonoBehaviour
    {
        [Header("Настройки пропеллера")]
        [Tooltip("Объект, который будет вращаться (если пусто, будет крутиться сам объект со скриптом)")]
        [SerializeField] private Transform _propellerTransform;

        [Tooltip("Ось вращения. Обычно Z (0, 0, 1) или X (1, 0, 0). Зависит от модели.")]
        [SerializeField] private Vector3 _rotationAxis = new Vector3(0, 0, 1);

        [Tooltip("Скорость вращения (в градусах в секунду)")]
        [SerializeField] private float _degreesPerSecond = 90f;

        [Tooltip("В какую сторону крутить: true - по часовой, false - против")]
        [SerializeField] private bool _clockwise = true;

        private Tween _rotationTween;

        private void Start()
        {
            if (_propellerTransform == null)
                _propellerTransform = transform;

            StartRotation();
        }

        private void StartRotation()
        {
            if (_degreesPerSecond <= 0) 
                return;

            _rotationTween?.Kill();

            float duration = 360f / _degreesPerSecond;

            float direction = _clockwise ? 1f : -1f;
            Vector3 finalRotation = _rotationAxis * (360f * direction);

            _rotationTween = _propellerTransform
                .DOLocalRotate(finalRotation, duration, RotateMode.LocalAxisAdd)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Restart);
        }

        private void OnValidate()
        {
            if (Application.isPlaying && _propellerTransform != null)
            {
                StartRotation();
            }
        }

        private void OnDestroy()
        {
            _rotationTween?.Kill();
        }
    }
}