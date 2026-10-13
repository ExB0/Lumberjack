using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using Loot;

namespace GameResources
{
    public sealed class ResourceSpawner : MonoBehaviour
    {
        private sealed class SpawnState
        {
            public ResourceRespawnPoint Point;
            public Resource Current;
            public GameObject Visual;
            public Tween DelayTween;
            public Tween EmergeTween;
        }

        [SerializeField] private ResourceRegistry _registry;
        [SerializeField] private LootFactory _lootFactory;

        private readonly List<SpawnState> _states = new();
        private bool _isStarted;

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
                if (!ValidatePoint(point)) continue;

                SpawnState state = new() { Point = point };
                _states.Add(state);
                CreateVisual(state);

                state.Current = point.InitialResource;
                if (state.Current == null)
                    SpawnImmediately(state);
                else
                    Configure(state, true);
            }

            _isStarted = true;
        }

        private void OnEnable()
        {
            if (!_isStarted) return;

            foreach (SpawnState state in _states)
            {
                if (state.Current != null && state.Current.IsAvailable)
                    Configure(state, true);
                else if (state.Current != null)
                    OnResourceUnavailable(state.Current);
                else
                    SpawnImmediately(state);
            }
        }

        private void OnDisable()
        {
            foreach (SpawnState state in _states)
            {
                state.DelayTween?.Kill();
                state.EmergeTween?.Kill();
                state.DelayTween = null;
                state.EmergeTween = null;

                if (state.Current != null)
                {
                    state.Current.Unavailable -= OnResourceUnavailable;
                    _registry?.Unregister(state.Current);
                }

                if (state.Visual != null) state.Visual.SetActive(false);
            }
        }

        private bool ResolveDependencies()
        {
            if (_registry != null && _lootFactory != null) return true;

            Debug.LogError("ResourceSpawner: ResourceRegistry or LootFactory is missing.", this);
            return false;
        }

        private bool ValidatePoint(ResourceRespawnPoint point)
        {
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

        private void Configure(SpawnState state, bool register)
        {
            if (state.Current == null) return;

            state.Current.SetRuntimeDependencies(_lootFactory);
            state.Current.Unavailable -= OnResourceUnavailable;
            state.Current.Unavailable += OnResourceUnavailable;
            if (register) _registry.Register(state.Current);
        }

        private void SpawnImmediately(SpawnState state)
        {
            state.Current = Instantiate(state.Point.Prefab, state.Point.transform.position,
                state.Point.transform.rotation, state.Point.transform);
            Configure(state, true);
        }

        private void OnResourceUnavailable(Resource resource)
        {
            SpawnState state = _states.Find(item => item.Current == resource);
            if (state == null) return;

            resource.Unavailable -= OnResourceUnavailable;
            _registry.Unregister(resource);
            if (!isActiveAndEnabled) return;
            if (state.DelayTween != null || state.EmergeTween != null) return;

            if (state.Visual != null) state.Visual.SetActive(true);
            state.DelayTween = DOVirtual.DelayedCall(state.Point.RespawnDelay,
                () => BeginRespawn(state)).SetRecyclable(false);
        }

        private void BeginRespawn(SpawnState state)
        {
            state.DelayTween = null;
            if (!isActiveAndEnabled || !gameObject.scene.isLoaded) return;

            if (state.Current != null) Destroy(state.Current.gameObject);
            state.Current = Instantiate(state.Point.Prefab, state.Point.transform.position,
                state.Point.transform.rotation, state.Point.transform);

            Vector3 target = state.Point.transform.position;
            state.Current.transform.position = target - Vector3.up * state.Point.EmergeDepth;
            Configure(state, false);

            if (state.Visual != null) state.Visual.SetActive(false);
            state.EmergeTween = state.Current.transform.DOMove(target, state.Point.EmergeDuration)
                .SetEase(state.Point.EmergeEase)
                .SetRecyclable(false)
                .OnComplete(() => CompleteRespawn(state));
        }

        private void CompleteRespawn(SpawnState state)
        {
            state.EmergeTween = null;
            if (state.Current != null && state.Current.IsAvailable)
                _registry.Register(state.Current);
        }

        private void CreateVisual(SpawnState state)
        {
            if (state.Point.RespawnVisualPrefab == null) return;
            state.Visual = Instantiate(state.Point.RespawnVisualPrefab, state.Point.transform);
            state.Visual.transform.localPosition = Vector3.zero;
            state.Visual.transform.localRotation = Quaternion.identity;
            state.Visual.SetActive(false);
        }
    }
}
