using System;
using Audio;
using Buildings;
using DG.Tweening;
using Environment;
using Player;
using UnityEngine;
using UnloadingArea;

namespace Animations
{
    [RequireComponent(typeof(CameraShaker), typeof(UnitSwitcher))]
    public class AppearEffect : MonoBehaviour
    {
        private const float MinimumDuration = 0.01f;

        [SerializeField]
        [Min(MinimumDuration)]
        private float _scaleDuration = 0.5f;
        [SerializeField]
        [Min(MinimumDuration)]
        private float _rotationDuration = 0.5f;
        [SerializeField]
        [Min(MinimumDuration)]
        private float _jumpDuration = 0.3f;
        [SerializeField]
        [Min(MinimumDuration)]
        private float _fallDuration = 0.1f;
        [SerializeField]
        [Min(0f)]
        private float _jumpHeight = 2f;
        [SerializeField] private float _rotationAngle = 360f;
        [SerializeField] private float _verticalOffset = 1f;
        [SerializeField] private Ease _jumpEase = Ease.OutQuad;
        [SerializeField] private Ease _fallEase = Ease.InQuad;
        [SerializeField] private Ease _scaleEase = Ease.OutBack;
        [SerializeField] private Ease _rotationEase = Ease.OutQuad;
        [SerializeField] private Vector3 _initialScale = Vector3.zero;
        [SerializeField] private Vector3 _initialRotation = Vector3.zero;
        [SerializeField] private Vector3 _targetScale = Vector3.one;
        [SerializeField] private ParticleSystem _particleSystem;

        private Voiceover _voiceover;
        private Sequence _currentSequence;
        private UnitSwitcher _unitSwitcher;
        private SpawnPointer _spawnPointer;
        private CameraShaker _cameraShaker;
        private Quaternion _prefabRotation;
        private GameObject _pendingCustomPrefab;
        private Quaternion _placementRotation = Quaternion.identity;

        public event Action<BackpackStacks, BuildingUpgradeBoard> Builted;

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

            _currentSequence = DOTween.Sequence();

            foreach (IAppearAnimation animation in CreateAnimations())
            {
                animation.AddTo(_currentSequence, transform);
            }

            _currentSequence.SetRecyclable(false).OnComplete(
                () =>
                {
                    CompleteAnimation(onCreated);

                    if (_voiceover != null)
                    {
                        _voiceover.Play();
                    }
                });
        }

        public void PlayWithPrefab(
            GameObject prefab,
            Vector3 position,
            Quaternion rotation,
            Action<GameObject> onCreated = null)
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

        private IAppearAnimation[] CreateAnimations()
        {
            return new IAppearAnimation[]
            {
                new ScaleAppearAnimation(_targetScale, Mathf.Max(MinimumDuration, _scaleDuration), _scaleEase),
                new RotationAppearAnimation(
                    _placementRotation,
                    Quaternion.Euler(_initialRotation),
                    _rotationAngle,
                    Mathf.Max(MinimumDuration, _rotationDuration),
                    _rotationEase),
                new JumpAppearAnimation(
                    _jumpHeight,
                    Mathf.Max(MinimumDuration, _jumpDuration),
                    _jumpEase,
                    Mathf.Max(MinimumDuration, _fallDuration),
                    _fallEase),
            };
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

            AppearParticles.Play(_particleSystem, transform, createdObject);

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
                Debug.LogError($"AppearEffect {name}: UnitSwitcher is missing.", this);

                isValid = false;
            }

            if (_spawnPointer == null)
            {
                Debug.LogError($"AppearEffect {name}: SpawnPointer is missing.", this);

                isValid = false;
            }

            return isValid;
        }
    }
}