using UnityEngine;
using DG.Tweening;

namespace Room
{
    [RequireComponent(typeof(Collider))]
    public class OpenableContainer : MonoBehaviour
    {
        [Header("Целевой объект (дверь/крышка)")]
        [Tooltip("Transform двери или крышки, которая будет вращаться. Пивот должен быть на петлях!")]
        [SerializeField] private Transform _doorTransform;

        [Tooltip("Локальный поворот открытого состояния (например, (0, 90, 0) для двери, (-100, 0, 0) для крышки сундука)")]
        [SerializeField] private Vector3 _openLocalEulerAngles = new Vector3(0, 90, 0);

        [Header("Настройки анимации")]
        [SerializeField] private float _animationDuration = 0.6f;
        [SerializeField] private Ease _openEase = Ease.OutBack;
        [SerializeField] private Ease _closeEase = Ease.InOutQuad;
        [SerializeField] private bool _isOpen = false;

        private Quaternion _closedRotation;
        private Quaternion _openRotation;

        private bool _isAnimating = false;

        private void Awake()
        {
            if (_doorTransform == null)
            {
                _doorTransform = transform;
            }

            _closedRotation = _doorTransform.localRotation;
            _openRotation = _closedRotation * Quaternion.Euler(_openLocalEulerAngles);
        }

        public void Toggle()
        {
            if (_isAnimating)
            {
                return;
            }

            _isOpen = !_isOpen;
            _isAnimating = true;

            Quaternion targetRotation = _isOpen ? _openRotation : _closedRotation;
            Ease targetEase = _isOpen ? _openEase : _closeEase;

            _doorTransform.DOKill();

            _doorTransform.DOLocalRotateQuaternion(targetRotation, _animationDuration)
                .SetEase(targetEase)
                .OnComplete(() => _isAnimating = false);
        }
    }
}
