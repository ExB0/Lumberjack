using Cysharp.Threading.Tasks;
using Loot;
using Player;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.AI;
using UnloadingArea.Trading;
using GameResources;
using Player.Toolkit;
using System.Collections;

namespace Helper
{
    [RequireComponent(typeof(HelperMovement), typeof(NavMeshAgent))]
    public sealed class Helper : MonoBehaviour
    {
        private const float ExcludedResetInterval = 10f;
        private const float DirectionThresholdSquared = 0.001f;
        private const float MinimumRetryDelay = 0.1f;
        private const int PollingDelayMilliseconds = 100;

        private static readonly int RunParameter =
            Animator.StringToHash("Run");

        private static readonly int HarvestParameter =
            Animator.StringToHash("Harvest");

        private readonly HashSet<Resource> ExcludedResources = new();
        private readonly HashSet<LootItem> AttemptedLoot = new();

        [Header("Components")]
        [SerializeField] private Collector _collector;
        [SerializeField] private Animator _animator;

        [Header("Harvest")]
        [SerializeField, Min(1)] private int _damagePerHit = 1;

        [SerializeField, Min(0.05f)] private float _approachDistance = 0.2f;
        [SerializeField, Min(1f)] private float _missingHitTimeout = 5f;
        [SerializeField, Min(0.01f)] private float _hitWindowDuration = 0.15f;
        [SerializeField, Min(MinimumRetryDelay)] private float _retryDelay = 0.2f;

        private HelperMovement _movement;
        private ResourceRegistry _registry;
        private Trader _trader;
        private PlayerWallet _wallet;
        private LootType _lootType;
        private Resource _targetResource;
        private Transform _targetExtractionPoint;
        private ResourceToolSelector _toolSelector;
        private Coroutine _hitWindowCoroutine;
        private ResourceLootBatch _lootBatch;
        private CancellationTokenSource _operation;
        private bool _isRunning;
        private bool _isHitWindowOpen;
        private bool _hasHitThisWindow;
        private float _lastHitTime;
        private float _nextExcludedResetTime;

        public HelperState State { get; private set; }

        public Trader HomeTrader => _trader;
        public Collector Collector => _collector;

        private void Awake()
        {
            _movement = GetComponent<HelperMovement>();
            HelperToolHolder toolHolder = GetComponentInChildren<HelperToolHolder>(true);
            if (toolHolder != null)
            {
                toolHolder.InitializeHolder();
                _toolSelector = toolHolder.Selector;
            }
        }

        private void OnDisable()
        {
            StopWork();
        }

        public bool Initialize(
            ResourceRegistry registry,
            Trader trader,
            PlayerWallet wallet,
            LootType lootType)
        {
            if (_toolSelector == null)
            {
                HelperToolHolder toolHolder = GetComponentInChildren<HelperToolHolder>(true);
                if (toolHolder != null)
                {
                    toolHolder.InitializeHolder();
                    _toolSelector = toolHolder.Selector;
                }
            }

            if (_collector == null ||
                !_collector.isActiveAndEnabled ||
                _collector.BackpackStacks == null ||
                _animator == null ||
                _toolSelector == null ||
                _movement == null ||
                registry == null ||
                trader == null ||
                wallet == null ||
                trader.HelperDeliveryPoint == null)
            {
                return false;
            }

            _registry = registry;
            _trader = trader;
            _wallet = wallet;
            _lootType = lootType;

            _collector.SetAutomaticPickup(false);

            _animator.applyRootMotion = false;

            return true;
        }

        public void StartWork()
        {
            if (_isRunning ||
                !isActiveAndEnabled ||
                _trader == null)
            {
                return;
            }

            _operation = new CancellationTokenSource();

            RunAsync(_operation).Forget();
        }
        
        public void StopWork()
        {
            _operation?.Cancel();
            CloseHitWindow();

            if (_toolSelector != null)
                _toolSelector.Hide();

            if (_collector != null)
                _collector.CancelPendingCollections();

            if (_movement != null)
                _movement.Stop();

            SetState(HelperState.Stopped);
        }
        
        public void AnimationHit()
        {
            if (State != HelperState.Harvesting ||
                _operation == null ||
                _operation.IsCancellationRequested ||
                Time.timeScale <= 0f ||
                _targetResource == null ||
                !_targetResource.IsAvailable)
            {
                return;
            }

            CloseHitWindow();
            if (_toolSelector == null || !_toolSelector.SetHitWindow(true))
                return;

            _isHitWindowOpen = true;
            _hasHitThisWindow = false;
            _hitWindowCoroutine = StartCoroutine(CloseHitWindowAfterDelay());
        }

        public void TryApplyToolDamage(ToolDamageHitbox hitbox, Resource resource)
        {
            if (State != HelperState.Harvesting ||
                !_isHitWindowOpen ||
                _hasHitThisWindow ||
                hitbox == null ||
                _toolSelector == null ||
                !_toolSelector.IsSelected(hitbox) ||
                resource == null ||
                resource != _targetResource ||
                !resource.IsAvailable)
            {
                return;
            }

            _hasHitThisWindow = true;
            _lastHitTime = Time.time;
            resource.TakeDamage(_damagePerHit);
        }
        
        public void ApplyUpgrades(
            float speed,
            int capacity,
            int damage)
        {
            NavMeshAgent agent = GetComponent<NavMeshAgent>();

            if (agent != null)
                agent.speed = Mathf.Max(0.1f, speed);

            _damagePerHit = Mathf.Max(1, damage);

            if (_collector != null &&
                _collector.BackpackStacks != null)
            {
                _collector.BackpackStacks.SetCapacity(capacity);
            }
        }
        

        private async UniTask RunAsync(
            CancellationTokenSource operation)
        {
            _isRunning = true;

            CancellationToken token =
                operation.Token;

            try
            {
                while (isActiveAndEnabled &&
                       !token.IsCancellationRequested)
                {
                    token.ThrowIfCancellationRequested();

                    if (_trader == null ||
                        !_trader.isActiveAndEnabled)
                    {
                        SetState(HelperState.Waiting);

                        await RetryAsync(token);

                        continue;
                    }

                    int carriedAmount =
                        _collector.BackpackStacks.GetAmount(
                            _lootType);
                    
                    if (carriedAmount >=
                        _collector.BackpackStacks.Capacity)
                    {
                        await ReturnAndDeliverAsync(token);

                        continue;
                    }

                    SetState(HelperState.Searching);

                    ResetExcludedResourcesIfNeeded();

                    bool resourceFound =
                        _registry.TryReserveNearest(
                            _lootType,
                            transform.position,
                            this,
                            ExcludedResources,
                            out _targetResource);
                    
                    if (!resourceFound)
                    {
                        int availableAmount =
                            _collector.BackpackStacks.GetAmount(_lootType);

                        if (availableAmount > 0)
                        {
                            await ReturnAndDeliverAsync(token);
                        }
                        else
                        {
                            SetState(HelperState.Waiting);
                            await RetryAsync(token);
                        }

                        continue;
                    }

                    _lootBatch =
                        _targetResource.LootBatch;

                    _targetExtractionPoint =
                        _targetResource.ExtractionPoint;

                    if (_targetExtractionPoint == null)
                    {
                        Debug.LogWarning(
                            $"{nameof(Helper)}: resource '{_targetResource.name}' has no {nameof(ResourceExtractionPoint)}.",
                            _targetResource);

                        ExcludedResources.Add(_targetResource);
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
            catch (OperationCanceledException)
                when (token.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(
                    exception,
                    this);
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

        private async UniTask ProcessResourceAsync(
            CancellationToken token)
        {
            SetState(HelperState.Moving);

            HelperMoveResult moveResult =
                await MoveToAsync(
                    _targetExtractionPoint,
                    0f,
                    token,
                    IsTargetResourceAvailable);

            if (moveResult == HelperMoveResult.Arrived &&
                _targetResource != null &&
                _targetResource.IsAvailable)
            {
                bool harvested =
                    await HarvestAsync(token);

                if (!harvested &&
                    _targetResource != null)
                {
                    ExcludedResources.Add(
                        _targetResource);
                }
            }
            else if (_targetResource != null &&
                     _targetResource.IsAvailable)
            {
                ExcludedResources.Add(
                    _targetResource);

                SetState(HelperState.Waiting);

                await RetryAsync(token);

                return;
            }

            await CollectBatchAsync(token);
        }

        private async UniTask<bool> HarvestAsync(
            CancellationToken token)
        {
            _movement.Stop();

            FaceTargetResource();

            _lastHitTime = Time.time;

            if (_toolSelector == null || !_toolSelector.ShowFor(_lootType))
            {
                Debug.LogWarning($"{nameof(Helper)}: no tool configured for {_lootType}.", this);
                return false;
            }

            SetState(HelperState.Harvesting);

            try
            {
                while (_targetResource != null &&
                       _targetResource.IsAvailable)
                {
                    token.ThrowIfCancellationRequested();

                    if (Time.time - _lastHitTime >
                        _missingHitTimeout)
                    {
                        Debug.LogWarning(
                            "Helper: harvest AnimationHit was not received.",
                            this);

                        return false;
                    }

                    await UniTask.Delay(
                        PollingDelayMilliseconds,
                        cancellationToken: token);
                }

                return true;
            }
            finally
            {
                CloseHitWindow();
                if (_toolSelector != null)
                    _toolSelector.Hide();
                SetState(HelperState.Idle);
            }
        }

        private IEnumerator CloseHitWindowAfterDelay()
        {
            yield return new WaitForSeconds(_hitWindowDuration);

            _hitWindowCoroutine = null;
            _isHitWindowOpen = false;
            if (_toolSelector != null)
                _toolSelector.SetHitWindow(false);
        }

        private void CloseHitWindow()
        {
            if (_hitWindowCoroutine != null)
            {
                StopCoroutine(_hitWindowCoroutine);
                _hitWindowCoroutine = null;
            }

            _isHitWindowOpen = false;
            if (_toolSelector != null)
                _toolSelector.SetHitWindow(false);
        }
        
        private async UniTask CollectBatchAsync(
            CancellationToken token)
        {
            if (_lootBatch == null)
                return;

            AttemptedLoot.Clear();

            BackpackStacks backpack = _collector.BackpackStacks;

            while (true)
            {
                token.ThrowIfCancellationRequested();

                LootItem lootItem = FindNearestAvailableLoot();

                if (lootItem == null)
                    return;

                if (lootItem.Amount > backpack.Capacity)
                {
                    AttemptedLoot.Add(lootItem);
                    continue;
                }

                if (!backpack.CanFit(lootItem.Amount))
                {
                    if (backpack.GetAmount(_lootType) > 0)
                    {
                        await ReturnAndDeliverAsync(token);
                    }
                    else
                    {
                        await RetryAsync(token);
                    }

                    continue;
                }

                AttemptedLoot.Add(lootItem);

                SetState(HelperState.Collecting);

                LootItem targetLoot = lootItem;

                HelperMoveResult moveResult = await MoveToAsync(
                    targetLoot.transform,
                    _approachDistance,
                    token,
                    () => targetLoot != null && targetLoot.IsAvailable);

                if (moveResult != HelperMoveResult.Arrived)
                    continue;

                SetState(HelperState.Idle);

                await CollectLootAsync(targetLoot, token);
            }
        }

        private async UniTask ReturnAndDeliverAsync(
            CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                token.ThrowIfCancellationRequested();

                int carriedAmount =
                    _collector.BackpackStacks.GetAmount(
                        _lootType);

                if (carriedAmount <= 0)
                {
                    return;
                }

                if (_trader == null ||
                    !_trader.isActiveAndEnabled ||
                    _trader.HelperDeliveryPoint == null)
                {
                    SetState(HelperState.Waiting);

                    await RetryAsync(token);

                    continue;
                }

                SetState(HelperState.Returning);

                HelperMoveResult moveResult =
                    await MoveToAsync(
                        _trader.HelperDeliveryPoint,
                        _approachDistance,
                        token,
                        () =>
                            _trader != null &&
                            _trader.isActiveAndEnabled);

                if (moveResult !=
                    HelperMoveResult.Arrived)
                {
                    SetState(HelperState.Waiting);

                    await RetryAsync(token);

                    continue;
                }

                SetState(HelperState.Delivering);

                await _trader.SellAllAsync(
                    _collector.BackpackStacks,
                    _wallet,
                    _lootType,
                    token);

                if (_collector.BackpackStacks.GetAmount(
                        _lootType) <= 0)
                {
                    return;
                }

                SetState(HelperState.Waiting);

                await RetryAsync(token);
            }
        }

        private async UniTask<bool> CollectLootAsync(
            LootItem lootItem,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            UniTaskCompletionSource<bool> completionSource =
                new UniTaskCompletionSource<bool>();

            using CancellationTokenRegistration registration =
                token.Register(
                    () =>
                        completionSource.TrySetCanceled(token));

            bool started =
                _collector.TryCollect(
                    lootItem,
                    success =>
                        completionSource.TrySetResult(success));

            if (!started)
            {
                completionSource.TrySetResult(false);
            }

            return await completionSource.Task;
        }

        private async UniTask<HelperMoveResult> MoveToAsync(
            Transform target,
            float stoppingDistance,
            CancellationToken token,
            Func<bool> canContinue = null)
        {
            token.ThrowIfCancellationRequested();

            UniTaskCompletionSource<HelperMoveResult> completionSource =
                new UniTaskCompletionSource<HelperMoveResult>();

            using CancellationTokenRegistration registration =
                token.Register(
                    () =>
                    {
                        completionSource.TrySetCanceled(token);

                        _movement.Stop();
                    });

            _movement.MoveTo(
                target,
                stoppingDistance,
                canContinue,
                result =>
                    completionSource.TrySetResult(result));

            return await completionSource.Task;
        }

        private UniTask RetryAsync(
            CancellationToken token)
        {
            float delay = Mathf.Max(
                MinimumRetryDelay,
                _retryDelay);

            return UniTask.Delay(
                TimeSpan.FromSeconds(delay),
                cancellationToken: token);
        }

        private LootItem FindNearestAvailableLoot()
        {
            LootItem nearestLoot = null;

            float nearestSquaredDistance =
                float.PositiveInfinity;

            foreach (LootItem lootItem
                     in _lootBatch.Items)
            {
                if (lootItem == null ||
                    !lootItem.IsAvailable ||
                    lootItem.LootType != _lootType ||
                    AttemptedLoot.Contains(lootItem))
                {
                    continue;
                }

                float squaredDistance =
                    (lootItem.transform.position -
                     transform.position).sqrMagnitude;

                if (squaredDistance >=
                    nearestSquaredDistance)
                {
                    continue;
                }

                nearestSquaredDistance =
                    squaredDistance;

                nearestLoot = lootItem;
            }

            return nearestLoot;
        }

        private void FaceTargetResource()
        {
            if (_targetResource == null)
            {
                return;
            }

            Vector3 direction =
                _targetResource.transform.position -
                transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude <=
                DirectionThresholdSquared)
            {
                return;
            }

            transform.rotation =
                Quaternion.LookRotation(direction);
        }

        private void ResetExcludedResourcesIfNeeded()
        {
            if (Time.time <
                _nextExcludedResetTime)
            {
                return;
            }

            ExcludedResources.Clear();

            _nextExcludedResetTime =
                Time.time +
                ExcludedResetInterval;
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

            AttemptedLoot.Clear();
        }

        private bool IsTargetResourceAvailable()
        {
            return _targetResource != null &&
                   _targetResource.IsAvailable;
        }

        private void SetState(
            HelperState state)
        {
            State = state;

            if (_animator == null)
            {
                return;
            }

            bool isMoving =
                state == HelperState.Moving ||
                state == HelperState.Returning ||
                state == HelperState.Collecting;

            _animator.SetBool(
                RunParameter,
                isMoving);

            _animator.SetBool(
                HarvestParameter,
                state == HelperState.Harvesting);
        }
    }
}
