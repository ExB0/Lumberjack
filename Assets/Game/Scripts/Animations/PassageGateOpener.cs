using System;
using DG.Tweening;
using UnityEngine;

namespace Animations
{
    public sealed class PassageGateOpener : MonoBehaviour
    {
        [Header("Hinges")]
        [SerializeField] private GateHinge[] _hinges;

        [Header("Open")]
        [SerializeField, Min(0.01f)] private float _openDuration = 0.7f;

        [SerializeField] private Ease _openEase = Ease.OutQuad;

        [Header("After open")]
        [SerializeField] private bool _disableCollidersAfterOpen = true;

        private Collider[] _colliders;
        private Quaternion[] _startRotations;
        private bool _isOpen;
        private Sequence _openSequence;

        private void Awake()
        {
            _colliders = GetComponentsInChildren<Collider>(true);

            if (_hinges == null || _hinges.Length == 0)
            {
                Debug.LogError(
                    "PassageGateOpener: не назначено ни одной петли (Hinges).", this);
                enabled = false;
                return;
            }

            _startRotations = new Quaternion[_hinges.Length];

            for (int i = 0; i < _hinges.Length; i++)
            {
                if (_hinges[i].Hinge == null)
                {
                    Debug.LogError(
                        $"PassageGateOpener: Hinges[{i}] пустой.", this);
                    enabled = false;
                    return;
                }

                if (_hinges[i].Axis == Vector3.zero)
                {
                    GateHinge h = _hinges[i];
                    h.Axis = Vector3.up;
                    _hinges[i] = h;
                }

                _startRotations[i] = _hinges[i].Hinge.localRotation;
            }
        }

        private void OnDestroy()
        {
            _openSequence?.Kill();
        }

        public void Open()
        {
            if (_isOpen)
            {
                return;
            }

            _isOpen = true;

            if (_disableCollidersAfterOpen)
            {
                SetCollidersEnabled(false);
            }

            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            _openSequence?.Kill();
            _openSequence = DOTween.Sequence();

            for (int i = 0; i < _hinges.Length; i++)
            {
                GateHinge h = _hinges[i];
                if (h.Hinge == null)
                {
                    continue;
                }

                _openSequence.Join(
                    h.Hinge.DOLocalRotate(
                        h.Axis * h.OpenAngle,
                        _openDuration,
                        RotateMode.LocalAxisAdd));
            }

            _openSequence.SetEase(_openEase);
        }

        public void ResetGates()
        {
            _openSequence?.Kill();
            _openSequence = null;

            if (_hinges != null && _startRotations != null)
            {
                for (int i = 0; i < _hinges.Length; i++)
                {
                    if (_hinges[i].Hinge != null)
                    {
                        _hinges[i].Hinge.localRotation = _startRotations[i];
                    }
                }
            }

            SetCollidersEnabled(true);
            _isOpen = false;
        }

        private void SetCollidersEnabled(bool value)
        {
            if (_colliders == null)
            {
                return;
            }

            foreach (Collider collider in _colliders)
            {
                if (collider != null)
                {
                    collider.enabled = value;
                }
            }
        }

        [Serializable]
        public struct GateHinge
        {
            [Tooltip("Объект-петля, вокруг которого вращается створка. Pivot должен быть на краю створки.")]
            public Transform Hinge;

            [Tooltip("Угол открытия в градусах. Положительный/отрицательный задаёт сторону поворота.")]
            public float OpenAngle;

            [Tooltip("Ось вращения в локальных координатах петли. По умолчанию Y (поворот в горизонтальной плоскости).")]
            public Vector3 Axis;
        }
    }
}