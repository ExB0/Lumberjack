using Audio;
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
        private const float EmissionPerUnitWidth = 10f;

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
        private GameObject _pendingCustomPrefab;
        private SpawnPointer _spawnPointer;
        private CameraShaker _cameraShaker;
        private float _startPositionY;
        private Quaternion _placementRotation = Quaternion.identity;
        private Quaternion _prefabRotation;
        private Voiceover _voiceover;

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

        public void SetBackpackStacks(BackpackStacks backpackStacks, BuildingUpgradeBoard upgradeBoard)
        {
            Builted?.Invoke(backpackStacks, upgradeBoard);
        }

        public void SetVoiceover(Voiceover voiceover)
        {
            _voiceover = voiceover;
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

            float jumpUpTargetY = _startPositionY + _jumpHeight;
            float jumpDownTargetY = _startPositionY;

            _currentSequence
                .Join(CreateScaleTween())
                .Join(CreateRotationTween())
                .Join(CreateMoveYTween(jumpUpTargetY, _jumpDuration, _jumpEase))
                .Append(CreateMoveYTween(jumpDownTargetY, _fallDuration, _fallEase))
                .SetRecyclable(false)
                .OnComplete(() =>
                {
                    CompleteAnimation(onCreated);

                    if (_voiceover != null)
                    {
                        _voiceover.Play();
                    }
                });
        }

        public void PlayWithPrefab(GameObject prefab, Vector3 position, Quaternion rotation, Action<GameObject> onCreated = null)
        {
            if (!ValidateDependencies())
            {
                return;
            }

            if (_pendingCustomPrefab != null)
            {
                Destroy(_pendingCustomPrefab);
                _pendingCustomPrefab = null;
            }

            GameObject newVisual = Instantiate(prefab, transform);

            newVisual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Inverse(_prefabRotation));
            _pendingCustomPrefab = newVisual;

            Play(position, rotation, onCreated);
        }

        public void ResetToInitialState()
        {
            transform.localScale = _initialScale;

            transform.localRotation = Quaternion.Euler(_initialRotation);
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

        private Tween CreateMoveYTween(float targetPositionY, float duration, Ease ease)
        {
            float safeDuration = Mathf.Max(MinimumDuration, duration);

            return transform
                .DOMoveY(targetPositionY, safeDuration)
                .SetEase(ease);
        }

        private Tween CreateScaleTween()
        {
            float duration = Mathf.Max(MinimumDuration, _scaleDuration);

            return transform
                .DOScale(_targetScale, duration)
                .SetEase(_scaleEase);
        }

        private Tween CreateRotationTween()
        {
            float duration = Mathf.Max(
                MinimumDuration,
                _rotationDuration);

            return DOVirtual.Float(0f, 1f, duration, t =>
            {
                Quaternion spin = Quaternion.Euler(0f, _rotationAngle * t, 0f);
                Quaternion initial = Quaternion.Slerp(Quaternion.Euler(_initialRotation), Quaternion.identity, t);
                transform.rotation = _placementRotation * spin * initial;
            })
                .SetEase(_rotationEase);
        }

        private void CompleteAnimation(Action<GameObject> onCreated)
        {
            _currentSequence = null;
            transform.rotation = _placementRotation;

            GameObject createdObject = _pendingCustomPrefab;

            if (createdObject == null)
            {
                createdObject = TryGetComponent(out TradingTable table)
                    ? table.CreateTrader(_spawnPointer.transform)
                    : _unitSwitcher.Create(_spawnPointer.transform, transform);
            }
            else
            {
                _pendingCustomPrefab = null;
            }

            CreateParticleSystem(createdObject);

            if (_cameraShaker != null)
            {
                _cameraShaker.Shake(1);
            }

            onCreated?.Invoke(createdObject);
        }

        private void CreateParticleSystem(GameObject createdObject)
        {
            if (_particleSystem != null)
            {
                Vector3 spawnPosition = transform.position;

                ParticleSystem rootPs = Instantiate(_particleSystem, spawnPosition, Quaternion.identity, transform);

                float buildingWidth = GetObjectWidth(createdObject);
                float targetRadius = buildingWidth;

                ParticleSystem[] allSystems = rootPs.GetComponentsInChildren<ParticleSystem>();

                foreach (ParticleSystem ps in allSystems)
                {
                    var shape = ps.shape;
                    shape.radius = targetRadius;

                    var emission = ps.emission;

                    emission.rateOverTime = new ParticleSystem.MinMaxCurve(buildingWidth * EmissionPerUnitWidth);

                    ps.Play();
                }
            }
        }

        private float GetObjectWidth(GameObject obj)
        {
            const float FallbackWidth = 4f;

            if (obj == null)
            {
                return FallbackWidth;
            }

            Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();

            if (renderers == null || renderers.Length == 0)
            {
                return FallbackWidth;
            }

            Bounds bounds = default;
            bool hasBounds = false;

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            if (!hasBounds)
            {
                return FallbackWidth;
            }

            return Mathf.Max(bounds.size.x, bounds.size.z);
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