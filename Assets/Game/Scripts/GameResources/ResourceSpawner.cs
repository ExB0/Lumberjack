using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using Loot;

namespace GameResources
{
    public sealed class ResourceSpawner : MonoBehaviour
    {
        private const float RespawnRetryDelay = 0.1f;

        [SerializeField] private ResourceRegistry _registry;
        [SerializeField] private LootFactory _lootFactory;

        private readonly List<ResourceSpawnState> _states = new();
        private bool _isStarted;
        private bool _isQuitting;

        private void OnApplicationQuit() => _isQuitting = true;

        private void Start()
        {
            if (!ResolveDependencies())
            {
                enabled = false;
                return;
            }

            ResourceRespawnPoint[] points = GetComponentsInChildren<ResourceRespawnPoint>(true);
            foreach (ResourceRespawnPoint point in points)
            {
                if (!ValidatePoint(point))
                {
                    continue;
                }

                ResourceSpawnState state = new(point);
                _states.Add(state);

                state.SetCurrent(point.InitialResource);
                if (state.Current == null)
                {
                    ReactivateInitialResource(state);
                }
                else
                {
                    Configure(state, true);
                }
            }

            _isStarted = true;
        }

        private void OnEnable()
        {
            if (!_isStarted)
            {
                return;
            }

            foreach (ResourceSpawnState state in _states)
            {
                if (state.Current != null && state.Current.IsAvailable)
                {
                    Configure(state, true);
                }
                else if (state.Current != null)
                {
                    OnResourceUnavailable(state.Current);
                }
                else
                {
                    ReactivateInitialResource(state);
                }
            }
        }

        private void OnDisable()
        {
            foreach (ResourceSpawnState state in _states)
            {
                state.DelayTween?.Kill();
                state.EmergeTween?.Kill();
                state.SetDelayTween(null);
                state.SetEmergeTween(null);

                if (state.Current != null)
                {
                    state.Current.Unavailable -= OnResourceUnavailable;
                    _registry?.Unregister(state.Current);
                }

                if (state.Visual != null)
                {
                    state.Visual.SetActive(false);
                }
            }
        }

        private bool ResolveDependencies()
        {
            if (_registry != null && _lootFactory != null)
            {
                return true;
            }

            Debug.LogError("ResourceSpawner: ResourceRegistry or LootFactory is missing.", this);
            return false;
        }

        private bool ValidatePoint(ResourceRespawnPoint point)
        {
            if (point.InitialResource == null)
            {
                Debug.LogError($"ResourceSpawner: Initial resource is missing on {point.name}.", point);
                return false;
            }

            if (point.Prefab == null || point.Prefab.Config == null)
            {
                Debug.LogError($"ResourceSpawner: Resource prefab or config is missing on {point.name}.", point);
                return false;
            }

            if (point.InitialResource != null && point.InitialResource.transform.parent != point.transform)
            {
                Debug.LogError($"ResourceSpawner: Initial resource must be a direct child of {point.name}.", point);
                return false;
            }

            return true;
        }

        private void Configure(ResourceSpawnState state, bool register)
        {
            if (state.Current == null)
            {
                return;
            }

            state.Current.SetRuntimeDependencies(_lootFactory);
            state.Current.Unavailable -= OnResourceUnavailable;
            state.Current.Unavailable += OnResourceUnavailable;
            if (register)
            {
                _registry.Register(state.Current);
            }
        }

        private void ReactivateInitialResource(ResourceSpawnState state)
        {
            state.SetCurrent(state.Point.InitialResource);
            if (state.Current == null)
            {
                return;
            }

            state.Current.ResetForRespawn();
            state.Current.gameObject.SetActive(true);
            Configure(state, true);
        }

        private void OnResourceUnavailable(Resource resource)
        {
            // Resource.OnDisable also fires during scene teardown. Do not create respawn tweens then.
            if (_isQuitting || !Application.isPlaying || !gameObject.scene.isLoaded)
            {
                return;
            }
#if UNITY_EDITOR
            if (!UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }
#endif
            ResourceSpawnState state = _states.Find(item => item.Current == resource);
            if (state == null)
            {
                return;
            }

            resource.Unavailable -= OnResourceUnavailable;
            _registry.Unregister(resource);
            if (!isActiveAndEnabled)
            {
                return;
            }
            if (state.DelayTween != null || state.EmergeTween != null)
            {
                return;
            }

            if (state.Visual == null && (state.Point.ShowDepletedVisual || resource.LootType == LootType.Bamboo || resource.LootType == LootType.Palm))
            {
                CreateVisual(state);
            }

            if (state.Visual != null)
            {
                state.Visual.SetActive(true);
            }

            state.SetDelayTween(DOVirtual.DelayedCall(state.Point.RespawnDelay,
                () => BeginRespawn(state)).SetRecyclable(false));
        }

        private void BeginRespawn(ResourceSpawnState state)
        {
            state.SetDelayTween(null);
            if (!isActiveAndEnabled || !gameObject.scene.isLoaded)
            {
                return;
            }

            if (state.Current == null)
            {
                Debug.LogError($"ResourceSpawner: Initial resource is missing on {state.Point.name}.", state.Point);
                return;
            }

            // A short respawn delay must not interrupt falling or sinking.
            if (state.Current.IsDestroyAnimationPlaying)
            {
                state.SetDelayTween(DOVirtual.DelayedCall(RespawnRetryDelay,
                    () => BeginRespawn(state), false).SetRecyclable(false));
                return;
            }

            state.Current.ResetForRespawn();

            Vector3 target = state.Current.transform.position;
            state.Current.transform.position = target - Vector3.up * state.Point.EmergeDepth;
            Configure(state, false);
            state.Current.gameObject.SetActive(true);

            if (state.Visual != null)
            {
                state.Visual.SetActive(false);
            }

            state.SetEmergeTween(state.Current.transform.DOMove(target, state.Point.EmergeDuration)
                .SetEase(state.Point.EmergeEase)
                .SetRecyclable(false)
                .OnComplete(() => CompleteRespawn(state)));
        }

        private void CompleteRespawn(ResourceSpawnState state)
        {
            state.SetEmergeTween(null);
            if (state.Current != null && state.Current.IsAvailable)
            {
                _registry.Register(state.Current);
            }
        }

        private void CreateVisual(ResourceSpawnState state)
        {
            if (state.Point.RespawnVisualPrefab == null)
            {
                return;
            }
            GameObject visual = Instantiate(state.Point.RespawnVisualPrefab, state.Point.transform);
            if (state.Point.ShowDepletedVisual)
            {
                // The point keeps its solid footprint throughout the harvest cycle.
                foreach (Collider collider in visual.GetComponentsInChildren<Collider>(true))
                {
                    collider.enabled = false;
                }
            }
            state.SetVisual(visual);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.SetActive(false);
        }
    }
}
