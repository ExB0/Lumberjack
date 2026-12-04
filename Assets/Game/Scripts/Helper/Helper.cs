using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameResources;
using Loot;
using Player;
using Player.Toolkit;
using UnityEngine;
using UnityEngine.AI;
using UnloadingArea.Trading;

namespace Helper
{
    [RequireComponent(typeof(HelperMovement), typeof(NavMeshAgent))]
    public sealed class Helper : MonoBehaviour
    {
        private const float MinimumAgentSpeed = 0.1f;
        private const float ExcludedResetInterval = 10f;
        private const float MinimumRetryDelay = 0.1f;

        private static readonly int RunParameter = Animator.StringToHash("Run");
        private static readonly int HarvestParameter = Animator.StringToHash("Harvest");
        private static readonly int IsPickaxeParameter = Animator.StringToHash("IsPickaxe");

        private readonly HashSet<Resource> _excludedResources = new();

        [SerializeField] private Collector _collector;
        [SerializeField] private Animator _animator;
        [SerializeField]
        [Min(1)]
        private int _damagePerHit = 1;
        [SerializeField]
        [Min(0.05f)]
        private float _approachDistance = 0.2f;
        [SerializeField]
        [Min(1f)]
        private float _missingHitTimeout = 5f;
        [SerializeField]
        [Min(0.1f)]
        private float _harvestRange = 2f;
        [SerializeField]
        [Min(MinimumRetryDelay)]
        private float _retryDelay = 0.2f;

        private HelperMovement _movement;
        private ResourceRegistry _registry;
        private Trader _trader;
        private HelperHarvest _harvest;
        private HelperHauling _hauling;
        private LootType _lootType;
        private Resource _targetResource;
        private Transform _targetExtractionPoint;
        private ResourceToolSelector _toolSelector;
        private ResourceLootBatch _lootBatch;
        private CancellationTokenSource _operation;
        private bool _isRunning;
        private float _nextExcludedResetTime;

        public HelperState State { get; private set; }

        public Collector Collector => _collector;

        public bool Initialize(ResourceRegistry registry, Trader trader, PlayerWallet wallet, LootType lootType)
        {
            if (_toolSelector == null)
            {
                InitializeToolSelector();
            }

            if (_collector == null || !_collector.isActiveAndEnabled || _collector.BackpackStacks == null ||
                _animator == null || _toolSelector == null || _movement == null || registry == null || trader == null ||
                wallet == null || trader.HelperDeliveryPoint == null)
            {
                return false;
            }

            _registry = registry;
            _trader = trader;
            _harvest = new HelperHarvest(GetComponent<NavMeshAgent>(), _toolSelector, SetState);
            _hauling = new HelperHauling(
                _movement,
                _collector,
                trader,
                wallet,
                lootType,
                _approachDistance,
                SetState,
                RetryAsync);
            _lootType = lootType;

            GetComponentInChildren<HelperCloakPrint>(true)?.Show(lootType);

            _collector.SetAutomaticPickup(false);

            _animator.applyRootMotion = false;

            return true;
        }

        public void StartWork()
        {
            if (_isRunning || !isActiveAndEnabled || _trader == null)
            {
                return;
            }

            _operation = new CancellationTokenSource();

            RunAsync(_operation).Forget();
        }

        public void StopWork()
        {
            _operation?.Cancel();

            if (_toolSelector != null)
            {
                _toolSelector.Hide();
            }

            if (_collector != null)
            {
                _collector.CancelPendingCollections();
            }

            if (_movement != null)
            {
                _movement.Stop();
            }

            SetState(HelperState.Stopped);
        }

        public void AnimationHit()
        {
            if (State != HelperState.Harvesting || _operation == null || _operation.IsCancellationRequested ||
                Time.timeScale <= 0f || _targetResource == null || !_targetResource.IsAvailable)
            {
                return;
            }

            _harvest.Hit(_targetResource, _harvestRange, _damagePerHit);
        }

        public void ApplyUpgrades(float speed, int capacity, int damage)
        {
            if (TryGetComponent<NavMeshAgent>(out var agent))
            {
                agent.speed = Mathf.Max(MinimumAgentSpeed, speed);
            }

            _damagePerHit = Mathf.Max(1, damage);

            if (_collector != null && _collector.BackpackStacks != null)
            {
                _collector.BackpackStacks.SetCapacity(capacity);
            }
        }

        private void Awake()
        {
            _movement = GetComponent<HelperMovement>();

            InitializeToolSelector();
        }

        private void OnDisable()
        {
            StopWork();
        }

        private void InitializeToolSelector()
        {
            HelperToolHolder holder = GetComponentInChildren<HelperToolHolder>(true);
            if (holder != null)
            {
                holder.InitializeHolder();
                _toolSelector = holder.Selector;
            }
        }

        private async UniTask RunAsync(CancellationTokenSource operation)
        {
            _isRunning = true;

            CancellationToken token = operation.Token;

            try
            {
                while (isActiveAndEnabled && !token.IsCancellationRequested)
                {
                    token.ThrowIfCancellationRequested();

                    if (_trader == null || !_trader.isActiveAndEnabled)
                    {
                        SetState(HelperState.Waiting);

                        await RetryAsync(token);

                        continue;
                    }

                    int carriedAmount = _collector.BackpackStacks.GetAmount(_lootType);

                    if (carriedAmount >= _collector.BackpackStacks.Capacity)
                    {
                        await _hauling.ReturnAndDeliverAsync(token);

                        continue;
                    }

                    SetState(HelperState.Searching);

                    ResetExcludedResourcesIfNeeded();

                    bool resourceFound = _registry.TryReserveNearest(
                        _lootType,
                        transform.position,
                        this,
                        _excludedResources,
                        out _targetResource);

                    if (!resourceFound)
                    {
                        if (carriedAmount > 0)
                        {
                            await _hauling.ReturnAndDeliverAsync(token);
                        }
                        else
                        {
                            SetState(HelperState.Waiting);
                            await RetryAsync(token);
                        }

                        continue;
                    }

                    _lootBatch = _targetResource.LootBatch;
                    _targetExtractionPoint = _targetResource.ExtractionPoint;

                    if (_targetExtractionPoint == null)
                    {
                        string message = $"Resource '{_targetResource.name}' has no {nameof(ResourceExtractionPoint)}.";
                        Debug.LogWarning(message, _targetResource);

                        _excludedResources.Add(_targetResource);
                        ReleaseCurrentResource();
                        await RetryAsync(token);
                        continue;
                    }

                    try
                    {
                        await ProcessResourceAsync(token);
                    }
                    finally
                    {
                        ReleaseCurrentResource();
                    }
                }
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
                ReleaseCurrentResource();

                if (_movement != null)
                {
                    _movement.Stop();
                }

                SetState(HelperState.Stopped);

                if (_operation == operation)
                {
                    _operation = null;
                }

                operation.Dispose();

                _isRunning = false;
            }
        }

        private async UniTask ProcessResourceAsync(CancellationToken token)
        {
            SetState(HelperState.Moving);

            HelperMoveResult moveResult = await _movement.MoveToAsync(
                _targetExtractionPoint,
                0f,
                token,
                IsTargetResourceAvailable);

            if (moveResult == HelperMoveResult.Arrived && IsTargetResourceAvailable())
            {
                _movement.Stop();
                bool harvested = await _harvest.HarvestAsync(_targetResource, _lootType, _missingHitTimeout, token);

                if (!harvested && _targetResource != null)
                {
                    _excludedResources.Add(_targetResource);
                }
            }
            else if (IsTargetResourceAvailable())
            {
                _excludedResources.Add(_targetResource);

                SetState(HelperState.Waiting);

                await RetryAsync(token);

                return;
            }

            await _hauling.CollectBatchAsync(_lootBatch, token);
        }

        private UniTask RetryAsync(CancellationToken token)
        {
            float delay = Mathf.Max(MinimumRetryDelay, _retryDelay);

            return UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: token);
        }

        private void ResetExcludedResourcesIfNeeded()
        {
            if (Time.time < _nextExcludedResetTime)
            {
                return;
            }

            _excludedResources.Clear();

            _nextExcludedResetTime = Time.time + ExcludedResetInterval;
        }

        private void ReleaseCurrentResource()
        {
            if (_targetResource != null)
            {
                _targetResource.ReleaseReservation(this);
            }

            _targetResource = null;
            _targetExtractionPoint = null;
            _lootBatch = null;
        }

        private bool IsTargetResourceAvailable()
        {
            return _targetResource != null && _targetResource.IsAvailable;
        }

        private void SetState(HelperState state)
        {
            State = state;

            if (_animator == null)
            {
                return;
            }

            bool isMoving = state == HelperState.Moving || state == HelperState.Returning ||
                state == HelperState.Collecting;

            _animator.SetBool(RunParameter, isMoving);

            bool isHarvesting = state == HelperState.Harvesting;

            _animator.SetBool(
                IsPickaxeParameter,
                isHarvesting && _toolSelector != null && _toolSelector.IsPickaxeSelected);
            _animator.SetBool(HarvestParameter, isHarvesting);
        }
    }
}