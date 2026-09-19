using System;
using UnityEngine;
using DG.Tweening;

namespace Animations
{
    public class AppearEffect : MonoBehaviour
    {
        [Header("Scale Animation")]
        [SerializeField]
        private Vector3 _targetScale = Vector3.one;
        [SerializeField]
        private float _scaleDuration = 0.5f;
        [SerializeField]
        private Ease _scaleEase = Ease.OutBack;

        [Header("Rotation Animation")]
        [SerializeField]
        private float _rotationAngle = 360f;
        [SerializeField]
        private float _rotationDuration = 0.5f;
        [SerializeField]
        private Ease _rotationEase = Ease.OutQuad;

        [Header("Jump Animation")]
        [SerializeField]
        private float _jumpHeight = 2f;
        [SerializeField]
        private float _jumpDuration = 0.3f;
        [SerializeField]
        private float _fallDuration = 0.1f;
        [SerializeField]
        private Ease _jumpEase = Ease.OutQuad;
        [SerializeField]
        private Ease _fallEase = Ease.InQuad;

        [Header("Initial State")]
        [SerializeField]
        private Vector3 _initialScale = Vector3.zero;
        [SerializeField]
        private Vector3 _initialRotation = Vector3.zero;
        [SerializeField]
        private float _offsetY = 1;

        private Sequence _currentSequence;
        private UnitSwitcher _unitSwitcher;
        private SpawnPointer _spawnPointer;
        private float _startY;

        private void Awake()
        {
            _unitSwitcher = GetComponent<UnitSwitcher>();
            _spawnPointer = GetComponentInChildren<SpawnPointer>();

            if (_spawnPointer == null)
            {
                Debug.LogWarning($"AppearEffect {name}: SpawnPointer is missing.", this);
                return;
            }

            if (_unitSwitcher == null)
            {
                // Debug.LogWarning($"Íà {name} îòñóòñòâóåò UnitSwitcher");
                return;
            }

            ResetToInitialState();
        }

        private void OnDestroy()
        {
            StopAnimation();
        }

        public void Play(Vector3 position) => Play(position, null);

        public void Play(Vector3 position, Action<GameObject> onCreated)
        {
            if (gameObject.activeSelf == false)
                gameObject.SetActive(true);

            ResetToInitialState();

            if (_currentSequence != null && _currentSequence.IsActive())
                _currentSequence.Kill();

            position.y += _offsetY;
            transform.position = position;

            _startY = transform.position.y;

            _currentSequence = DOTween.Sequence();

            _currentSequence.Join(GetScaleTween());
            _currentSequence.Join(GetRotationTween());
            _currentSequence.Join(GetJumpUpTween());
            _currentSequence.Append(GetJumpDownTween());

            _currentSequence.OnComplete(() =>
                                        {
                                            if (_unitSwitcher != null && _spawnPointer != null)
                                            {
                                                GameObject unit = _unitSwitcher.Create(
                                                    _spawnPointer.transform.position, transform);
                                                onCreated?.Invoke(unit);
                                            }
                                        });
        }

        private Tween GetScaleTween()
        {
            return transform.DOScale(_targetScale, _scaleDuration).SetEase(_scaleEase);
        }

        private Tween GetRotationTween()
        {
            return transform
                .DORotate(new Vector3(0, _rotationAngle, 0), _rotationDuration,
                          RotateMode.FastBeyond360)
                .SetEase(_rotationEase);
        }

        private Tween GetJumpUpTween()
        {
            return transform.DOMoveY(_startY + _jumpHeight, _jumpDuration).SetEase(_jumpEase);
        }

        private Tween GetJumpDownTween()
        {
            return transform.DOMoveY(_startY, _fallDuration).SetEase(_fallEase);
        }

        public void ResetToInitialState()
        {
            transform.localScale = _initialScale;
            transform.localRotation = Quaternion.Euler(_initialRotation);
        }

        public void StopAnimation()
        {
            if (_currentSequence != null && _currentSequence.IsActive())
                _currentSequence.Kill();
        }
    }
}
