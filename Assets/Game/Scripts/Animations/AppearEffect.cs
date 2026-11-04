using Buildings;
using DG.Tweening;
using Environment;
using Player;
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
        private Quaternion _placementRotation = Quaternion.identity;
        private Quaternion _prefabRotation;

        public event Action<BackpackStacks, BuildingUpgradeBoard> Builted;

        private void Awake()
        {
            _prefabRotation = transform.localRotation;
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

        public void SetBackpackStacks(BackpackStacks backpackStacks, BuildingUpgradeBoard upgradeBoard)
        {
            Builted?.Invoke(backpackStacks, upgradeBoard);
        }

        public void Play(
            Vector3 position,
            Action<GameObject> onCreated)
        {
            Play(position, Quaternion.identity, onCreated);
        }

        public void Play(Vector3 position, Quaternion rotation, Action<GameObject> onCreated)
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
            _placementRotation = rotation * _prefabRotation;
            transform.rotation = _placementRotation * Quaternion.Euler(_initialRotation);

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

            // Animate a full spin relative to the placement, not world zero.
            return DOVirtual.Float(0f, 1f, duration, t =>
            {
                Quaternion spin = Quaternion.Euler(0f, _rotationAngle * t, 0f);
                Quaternion initial = Quaternion.Slerp(Quaternion.Euler(_initialRotation), Quaternion.identity, t);
                transform.rotation = _placementRotation * spin * initial;
            }).SetEase(_rotationEase);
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
            transform.rotation = _placementRotation;

            GameObject createdObject =
                _unitSwitcher.Create(
                    _spawnPointer.transform,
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
