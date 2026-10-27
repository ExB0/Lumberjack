using DG.Tweening;
using Environment;
using System;
using UnityEngine;
using UnloadingArea;

namespace Animations
{
    [RequireComponent(typeof(CameraShaker), typeof(UnitSwitcher))]
    public class AppearEffect : MonoBehaviour
    {
        private const float MinimumDuration = 0.01f;

        [SerializeField] private ParticleSystem _particleSystem;

        [Header("Scale Animation")]
        [SerializeField] private Vector3 _targetScale = Vector3.one;
        [SerializeField, Min(MinimumDuration)] private float _scaleDuration = 0.5f;
        [SerializeField] private Ease _scaleEase = Ease.OutBack;

        [Header("Rotation Animation")]
        [SerializeField] private float _rotationAngle = 360f;
        [SerializeField, Min(MinimumDuration)] private float _rotationDuration = 0.5f;
        [SerializeField] private Ease _rotationEase = Ease.OutQuad;

        [Header("Jump Animation")]
        [SerializeField, Min(0f)] private float _jumpHeight = 2f;
        [SerializeField, Min(MinimumDuration)] private float _jumpDuration = 0.3f;
        [SerializeField, Min(MinimumDuration)] private float _fallDuration = 0.1f;
        [SerializeField] private Ease _jumpEase = Ease.OutQuad;
        [SerializeField] private Ease _fallEase = Ease.InQuad;

        [Header("Initial State")]
        [SerializeField] private Vector3 _initialScale = Vector3.zero;
        [SerializeField] private Vector3 _initialRotation = Vector3.zero;
        [SerializeField] private float _verticalOffset = 1f;

        private Sequence _currentSequence;
        private UnitSwitcher _unitSwitcher;
        private SpawnPointer _spawnPointer;
        private CameraShaker _cameraShaker;
        private float _startPositionY;

        private void Awake()
        {
            _cameraShaker = GetComponent<CameraShaker>();
            _unitSwitcher = GetComponent<UnitSwitcher>();
            _spawnPointer = GetComponentInChildren<SpawnPointer>();

            ValidateDependencies();
            ResetToInitialState();
        }

        private void OnDisable()
        {
            StopAnimation();
        }

        private void OnDestroy()
        {
            StopAnimation();
        }

        public void Play(Vector3 position)
        {
            Play(position, null);
        }

        public void Play(
            Vector3 position,
            Action<GameObject> onCreated)
        {
            if (!ValidateDependencies())
            {
                return;
            }

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            StopAnimation();
            ResetToInitialState();

            Vector3 startPosition = position;
            startPosition.y += _verticalOffset;

            transform.position = startPosition;

            _startPositionY = startPosition.y;

            _currentSequence = DOTween.Sequence();

            _currentSequence
                .Join(CreateScaleTween())
                .Join(CreateRotationTween())
                .Join(CreateJumpUpTween())
                .Append(CreateJumpDownTween())
                .SetRecyclable(false)
                .OnComplete(() =>
                    CompleteAnimation(onCreated));
        }

        public void ResetToInitialState()
        {
            transform.localScale = _initialScale;

            transform.localRotation =
                Quaternion.Euler(_initialRotation);
        }

        public void StopAnimation()
        {
            if (_currentSequence == null)
            {
                return;
            }

            _currentSequence.Kill();
            _currentSequence = null;
        }

        private Tween CreateScaleTween()
        {
            float duration = Mathf.Max(
                MinimumDuration,
                _scaleDuration);

            return transform
                .DOScale(
                    _targetScale,
                    duration)
                .SetEase(_scaleEase);
        }

        private Tween CreateRotationTween()
        {
            float duration = Mathf.Max(
                MinimumDuration,
                _rotationDuration);

            Vector3 rotation = new Vector3(
                0f,
                _rotationAngle,
                0f);

            return transform
                .DORotate(
                    rotation,
                    duration,
                    RotateMode.FastBeyond360)
                .SetEase(_rotationEase);
        }

        private Tween CreateJumpUpTween()
        {
            float duration = Mathf.Max(
                MinimumDuration,
                _jumpDuration);

            float targetPositionY =
                _startPositionY + _jumpHeight;

            return transform
                .DOMoveY(
                    targetPositionY,
                    duration)
                .SetEase(_jumpEase);
        }

        private Tween CreateJumpDownTween()
        {
            float duration = Mathf.Max(
                MinimumDuration,
                _fallDuration);

            return transform
                .DOMoveY(
                    _startPositionY,
                    duration)
                .SetEase(_fallEase);
        }

        private void CompleteAnimation(
            Action<GameObject> onCreated)
        {
            _currentSequence = null;

            GameObject createdObject =
                _unitSwitcher.Create(
                    _spawnPointer.transform.position,
                    transform);

            if (_particleSystem != null)
            {
                Vector3 spawnPosition = transform.position;

                ParticleSystem particleSystem = Instantiate(
                    _particleSystem, spawnPosition, Quaternion.identity, transform);

                particleSystem.transform.localScale = Vector3.one * 4f;
                particleSystem.Play();
            }

            if (_cameraShaker != null)
            {
                _cameraShaker.Shake(1);
            }

            onCreated?.Invoke(createdObject);
        }

        private bool ValidateDependencies()
        {
            bool isValid = true;

            if (_unitSwitcher == null)
            {
                Debug.LogError(
                    $"AppearEffect {name}: UnitSwitcher is missing.",
                    this);

                isValid = false;
            }

            if (_spawnPointer == null)
            {
                Debug.LogError(
                    $"AppearEffect {name}: SpawnPointer is missing.",
                    this);

                isValid = false;
            }

            return isValid;
        }
    }
}