using UnityEngine;
using DG.Tweening;

namespace Animations
{
    public class WindmillPropeller : MonoBehaviour
    {
        private const float DegreesPerTurn = 360f;

        [Tooltip("��� ��������. ������ Z (0, 0, 1) ��� X (1, 0, 0). ������� �� ������.")]
        [SerializeField] private Vector3 _rotationAxis = new Vector3(0, 0, 1);

        [Tooltip("�������� �������� (� �������� � �������)")]
        [SerializeField] private float _degreesPerSecond = 90f;

        [Tooltip("� ����� ������� �������: true - �� �������, false - ������")]
        [SerializeField] private bool _clockwise = true;

        private Tween _rotationTween;
        private Transform _propellerTransform;

        private void Start()
        {
                _propellerTransform = transform;

            StartRotation();
        }

        private void StartRotation()
        {
            if (_degreesPerSecond <= 0)
            {
                return;
            }

            _rotationTween?.Kill();

            float duration = DegreesPerTurn / _degreesPerSecond;

            float direction = _clockwise ? 1f : -1f;
            Vector3 finalRotation = _rotationAxis * (DegreesPerTurn * direction);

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