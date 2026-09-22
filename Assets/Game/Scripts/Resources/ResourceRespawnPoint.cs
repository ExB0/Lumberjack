using UnityEngine;

using DG.Tweening;

using Levels;
using Loot;

namespace GameResources
{
    public sealed class ResourceRespawnPoint : MonoBehaviour
    {
        private const float MinimumAnimationDuration = 0.01f;

        [Header("Resource")]
        [SerializeField] private Resource _resourcePrefab;
        [SerializeField] private Resource _initialResource;

        [Header("Scene Dependencies")]
        [SerializeField] private ResourceRegistry _registry;
        [SerializeField] private LootFactory _lootFactory;
        [SerializeField] private LevelCompletionTracker _levelTracker;

        [Header("Respawn")]
        [SerializeField, Min(0f)] private float _respawnDelay = 15f;
        [SerializeField, Min(0f)] private float _emergeDepth = 1.5f;
        [SerializeField, Min(MinimumAnimationDuration)] private float _emergeDuration = 0.8f;
        [SerializeField] private Ease _emergeEase = Ease.OutCubic;

        [Header("Respawn Visual")]
        [SerializeField] private GameObject _respawnVisualPrefab;

        private Resource _currentResource;
        private GameObject _respawnVisual;
        private Tween _respawnDelayTween;
        private Tween _emergeTween;
        private bool _isStarted;

        private void Awake()
        {
            CreateRespawnVisual();
        }

        private void OnEnable()
        {
            if (_levelTracker != null)
            {
                _levelTracker.Completed += OnLevelCompleted;

                if (_levelTracker.IsCompleted)
                {
                    OnLevelCompleted();
                    return;
                }
            }

            if (_isStarted)
            {
                Activate();
            }
        }

        private void Start()
        {
            if (!ValidateDependencies())
            {
                enabled = false;
                return;
            }

            if (!ValidateInitialResource())
            {
                enabled = false;
                return;
            }

            _currentResource = _initialResource;
            _initialResource = null;

            _isStarted = true;

            Activate();
        }

        private void OnDisable()
        {
            if (_levelTracker != null)
            {
                _levelTracker.Completed -= OnLevelCompleted;
            }

            KillTweens();
            UnsubscribeFromCurrentResource();
            HideRespawnVisual();
        }

        private void Activate()
        {
            if (_currentResource != null)
            {
                ConfigureCurrentResource(true);

                if (!_currentResource.IsAvailable)
                {
                    ScheduleRespawn(_currentResource);
                }

                return;
            }

            SpawnResourceImmediately();
        }

        private void ConfigureCurrentResource(bool registerResource)
        {
            if (_currentResource == null)
            {
                return;
            }

            ResourceRegistry registry =
                registerResource ? _registry : null;

            _currentResource.SetRuntimeDependencies(
                _lootFactory,
                registry);

            _currentResource.Unavailable -= OnResourceUnavailable;
            _currentResource.Unavailable += OnResourceUnavailable;
        }

        private void ScheduleRespawn(Resource previousResource)
        {
            if (!isActiveAndEnabled ||
                _respawnDelayTween != null ||
                _emergeTween != null)
            {
                return;
            }

            ShowRespawnVisual();

            float delay = Mathf.Max(0f, _respawnDelay);

            _respawnDelayTween = DOVirtual
                .DelayedCall(
                    delay,
                    () => BeginRespawn(previousResource))
                .SetRecyclable(false);
        }

        private void BeginRespawn(Resource previousResource)
        {
            _respawnDelayTween = null;

            if (!isActiveAndEnabled ||
                !gameObject.scene.isLoaded)
            {
                return;
            }

            UnsubscribeFromCurrentResource();

            if (previousResource != null)
            {
                Destroy(previousResource.gameObject);
            }

            _currentResource = null;

            HideRespawnVisual();
            SpawnResourceWithAnimation();
        }

        private void SpawnResourceImmediately()
        {
            _currentResource = Instantiate(
                _resourcePrefab,
                transform.position,
                transform.rotation,
                transform);

            ConfigureCurrentResource(true);
        }

        private void SpawnResourceWithAnimation()
        {
            Vector3 targetPosition = transform.position;

            Vector3 startPosition =
                targetPosition -
                Vector3.up * Mathf.Max(0f, _emergeDepth);

            _currentResource = Instantiate(
                _resourcePrefab,
                startPosition,
                transform.rotation,
                transform);

            ConfigureCurrentResource(false);

            float duration = Mathf.Max(
                MinimumAnimationDuration,
                _emergeDuration);

            _emergeTween = _currentResource.transform
                .DOMove(targetPosition, duration)
                .SetEase(_emergeEase)
                .SetRecyclable(false)
                .OnComplete(CompleteRespawn);
        }

        private void CompleteRespawn()
        {
            _emergeTween = null;

            if (_currentResource == null ||
                !_currentResource.IsAvailable)
            {
                return;
            }

            _currentResource.BindRegistry(_registry);
        }

        private void CreateRespawnVisual()
        {
            if (_respawnVisualPrefab == null)
            {
                return;
            }

            _respawnVisual = Instantiate(
                _respawnVisualPrefab,
                transform);

            _respawnVisual.transform.localPosition =
                Vector3.zero;

            _respawnVisual.transform.localRotation =
                Quaternion.identity;

            _respawnVisual.SetActive(false);
        }

        private void ShowRespawnVisual()
        {
            if (_respawnVisual == null)
            {
                return;
            }

            _respawnVisual.SetActive(true);
        }

        private void HideRespawnVisual()
        {
            if (_respawnVisual == null)
            {
                return;
            }

            _respawnVisual.SetActive(false);
        }

        private void KillTweens()
        {
            _respawnDelayTween?.Kill();
            _emergeTween?.Kill();

            _respawnDelayTween = null;
            _emergeTween = null;
        }

        private void UnsubscribeFromCurrentResource()
        {
            if (_currentResource == null)
            {
                return;
            }

            _currentResource.Unavailable -= OnResourceUnavailable;
        }

        private bool ValidateDependencies()
        {
            if (_resourcePrefab == null ||
                _resourcePrefab.Config == null)
            {
                Debug.LogError(
                    "ResourceRespawnPoint: Resource prefab or ResourceConfig is missing.",
                    this);

                return false;
            }

            if (_registry == null)
            {
                Debug.LogError(
                    "ResourceRespawnPoint: ResourceRegistry is not assigned.",
                    this);

                return false;
            }

            if (_lootFactory == null)
            {
                Debug.LogError(
                    "ResourceRespawnPoint: LootFactory is not assigned.",
                    this);

                return false;
            }

            return true;
        }

        private bool ValidateInitialResource()
        {
            if (_initialResource == null)
            {
                return true;
            }

            if (_initialResource.transform.parent == transform)
            {
                return true;
            }

            Debug.LogError(
                "ResourceRespawnPoint: Initial Resource must be a direct child.",
                this);

            return false;
        }

        private void OnLevelCompleted()
        {
            enabled = false;
        }

        private void OnResourceUnavailable(Resource resource)
        {
            if (resource != _currentResource)
            {
                return;
            }

            resource.Unavailable -= OnResourceUnavailable;

            ScheduleRespawn(resource);
        }
    }
}