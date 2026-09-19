using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Effects;
using Loot;
using Levels;
using UnityEngine;

namespace GameResources
{
    public sealed class ResourceRespawnPoint : MonoBehaviour
    {
        [Header("Resource")]
        [SerializeField]
        private Resource _resourcePrefab;
        [SerializeField]
        private Resource _initialResource;
        [SerializeField]
        private Transform _harvestPoint;

        [Header("Scene Dependencies")]
        [SerializeField]
        private ResourceRegistry _registry;
        [SerializeField]
        private LootFactory _lootFactory;
        [SerializeField]
        private ParticleSpawner _spawnParticles;

        [SerializeField]
        private LevelCompletionTracker _levelTracker;

        [Header("Respawn")]
        [SerializeField, Min(0.1f)]
        private float _respawnDelay = 15f;
        [SerializeField, Min(0.1f)]
        private float _visualFinishTimeout = 5f;
        [SerializeField]
        private bool _playEffectOnFirstSpawn;

        private Resource _current;
        private CancellationTokenSource _lifetime;
        private bool _started;
        private bool _spawnedOnce;
        private bool _waiting;
        private int _operationVersion;

        private void OnEnable()
        {
            _lifetime = new CancellationTokenSource();
            if (_levelTracker != null)
                _levelTracker.Completed += StopRespawning;
            if (_levelTracker != null && _levelTracker.IsCompleted)
            {
                StopRespawning();
                return;
            }

            if (_started)
                Activate();
        }

        private void Start()
        {
            if (_resourcePrefab == null || _resourcePrefab.Config == null ||
                !_resourcePrefab.enabled || !_resourcePrefab.gameObject.activeSelf ||
                _registry == null || _lootFactory == null)
            {
                Debug.LogError("ResourceRespawnPoint: assign an active Resource prefab " +
                                   "with Config, Registry and LootFactory.",
                               this);
                enabled = false;
                return;
            }

            if (_initialResource != null && _initialResource.transform.parent != transform)
            {
                Debug.LogError("Initial Resource must be a direct child of this point.", this);
                enabled = false;
                return;
            }

            _current = _initialResource;
            _initialResource = null;
            _spawnedOnce = _current != null;
            _started = true;
            Activate();
        }

        private void OnDisable()
        {
            if (_levelTracker != null)
                _levelTracker.Completed -= StopRespawning;
            _operationVersion++;
            Unsubscribe();

            _lifetime?.Cancel();
            _lifetime?.Dispose();
            _lifetime = null;
            _waiting = false;
        }

        private void StopRespawning()
        {
            enabled = false;
        }

        private void Activate()
        {
            if (_current != null)
            {
                ConfigureCurrent();

                if (!_current.IsAvailable)
                    ScheduleRespawn(_current);

                return;
            }

            if (_spawnedOnce)
                ScheduleRespawn(null);
            else
                SpawnResource();
        }

        private void ConfigureCurrent()
        {
            _current.SetRuntimeDependencies(_lootFactory, _registry, _harvestPoint);

            _current.Unavailable -= OnResourceUnavailable;
            _current.Unavailable += OnResourceUnavailable;
        }

        private void OnResourceUnavailable(Resource resource)
        {
            if (resource == _current)
                ScheduleRespawn(resource);
        }

        private void ScheduleRespawn(Resource previous)
        {
            if (_waiting || !isActiveAndEnabled || _lifetime == null)
                return;

            _waiting = true;

            RespawnAsync(previous, _operationVersion, _lifetime.Token).Forget();
        }

        private async UniTask RespawnAsync(Resource previous, int operationVersion,
                                           CancellationToken token)
        {
            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0.1f, _respawnDelay)),
                                    cancellationToken: token);

                float waited = 0f;

                while (previous != null && previous.gameObject.activeInHierarchy &&
                       waited < _visualFinishTimeout)
                {
                    await UniTask.Delay(100, cancellationToken: token);
                    waited += 0.1f;
                }

                token.ThrowIfCancellationRequested();

                Unsubscribe();

                if (previous != null)
                {
                    if (previous.gameObject.activeInHierarchy)
                    {
                        Debug.LogWarning("Resource destruction animation did not finish. " +
                                             "Removing the depleted instance.",
                                         this);
                    }

                    Destroy(previous.gameObject);
                    await UniTask.NextFrame(cancellationToken: token);
                }

                token.ThrowIfCancellationRequested();

                if (!isActiveAndEnabled || !gameObject.scene.isLoaded ||
                    operationVersion != _operationVersion)
                {
                    return;
                }

                _current = null;
                SpawnResource();
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
            finally
            {
                if (operationVersion == _operationVersion)
                    _waiting = false;
            }
        }

        private void SpawnResource()
        {
            bool playEffect = _spawnedOnce || _playEffectOnFirstSpawn;

            _current =
                Instantiate(_resourcePrefab, transform.position, transform.rotation, transform);

            _spawnedOnce = true;
            ConfigureCurrent();

            if (playEffect && _spawnParticles != null)
                _spawnParticles.Play(transform.position);
        }

        private void Unsubscribe()
        {
            if (_current != null)
                _current.Unavailable -= OnResourceUnavailable;
        }
    }
}
