using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameResources;
using Loot;
using Player;
using UnloadingArea;
using UnityEngine;
using UnityEngine.AI;

namespace Helpers
{
    [RequireComponent(typeof(HelperMovement), typeof(NavMeshAgent))]
    public sealed class Helper : MonoBehaviour
    {
        [SerializeField]
        private Collector _collector;
        [SerializeField]
        private Animator _animator;
        [SerializeField, Min(1)]
        private int _damagePerHit = 1;
        [SerializeField, Min(1)]
        [Tooltip("Deliver after collecting this many resource units, or sooner if no sources are available.")]
        private int _minimumDeliveryAmount = 20;
        [SerializeField, Min(0.05f)]
        private float _approachDistance = 0.2f;
        [SerializeField, Min(0.1f)]
        private float _harvestRange = 1.5f;
        [SerializeField, Min(1f)]
        private float _missingHitTimeout = 5f;
        [SerializeField, Min(0.1f)]
        private float _retryDelay = 1f;
        private static readonly int RunParameter = Animator.StringToHash("Run");
        private static readonly int HarvestParameter = Animator.StringToHash("Harvest");
        private HelperMovement _movement;
        private ResourceRegistry _registry;
        private Trader _trader;
        private PlayerWallet _wallet;
        private LootType _type;
        private Resource _target;
        private ResourceLootBatch _batch;
        private CancellationTokenSource _operation;
        private bool _running;
        private float _lastHitTime;
        private float _nextExcludedReset;
        private readonly HashSet<Resource> _excluded = new();
        private readonly HashSet<LootItem> _attemptedLoot = new();
        private Func<bool> _targetIsAvailable;
        public HelperState State { get; private set; }
        public Trader HomeTrader => _trader;
        private void Awake()
        {
            _movement = GetComponent<HelperMovement>();
            _targetIsAvailable = () => _target != null && _target.IsAvailable;
        }
        private void OnDisable() => StopWork();
        public bool Initialize(ResourceRegistry registry, Trader trader, PlayerWallet wallet,
                               LootType type)
        {
            if (_collector == null || !_collector.isActiveAndEnabled ||
                _collector.BackpackStacks == null || _animator == null || registry == null ||
                trader == null || wallet == null || trader.HelperDeliveryPoint == null)
                return false;
            _registry = registry;
            _trader = trader;
            _wallet = wallet;
            _type = type;
            _collector.SetAutomaticPickup(false);
            _animator.applyRootMotion = false;
            return true;
        }
        public void StartWork()
        {
            if (_running || !isActiveAndEnabled || _trader == null)
                return;
            _operation = new CancellationTokenSource();
            RunAsync(_operation).Forget();
        }
        public void StopWork()
        {
            _operation?.Cancel();
            if (_movement != null)
                _movement.Stop();
            SetState(HelperState.Stopped);
        }
        public void AnimationHit()
        {
            if (State != HelperState.Harvesting || _operation == null ||
                _operation.IsCancellationRequested || Time.timeScale <= 0f || _target == null ||
                !_target.IsAvailable)
                return;
            if (Vector3.Distance(transform.position, _target.InteractionPoint.position) >
                _harvestRange)
                return;
            _lastHitTime = Time.time;
            _target.TakeDamage(_damagePerHit);
        }
        private async UniTask RunAsync(CancellationTokenSource operation)
        {
            _running = true;
            CancellationToken token = operation.Token;
            try
            {
                while (true)
                {
                    token.ThrowIfCancellationRequested();
                    if (_trader == null || !_trader.isActiveAndEnabled)
                    {
                        SetState(HelperState.Waiting);
                        await RetryAsync(token);
                        continue;
                    }
                    int carriedAmount = _collector.BackpackStacks.GetAmount(_type);
                    if (carriedAmount >= Mathf.Max(1, _minimumDeliveryAmount))
                    {
                        await ReturnAndDeliverAsync(token);
                        continue;
                    }
                    SetState(HelperState.Searching);
                    if (Time.time >= _nextExcludedReset)
                    {
                        _excluded.Clear();
                        _nextExcludedReset = Time.time + 10f;
                    }
                    if (!_registry.TryReserveNearest(_type, transform.position, this, _excluded,
                                                     out _target))
                    {
                        if (carriedAmount > 0)
                            await ReturnAndDeliverAsync(token);
                        else
                        {
                            SetState(HelperState.Idle);
                            await RetryAsync(token);
                        }
                        continue;
                    }
                    _batch = _target.LootBatch;
                    try
                    {
                        SetState(HelperState.Moving);
                        HelperMoveResult result = await _movement.MoveToAsync(
                            _target.InteractionPoint, _approachDistance, token, _targetIsAvailable);
                        if (result == HelperMoveResult.Arrived && _target != null &&
                            _target.IsAvailable)
                        {
                            bool harvested = await HarvestAsync(token);
                            if (!harvested && _target != null)
                                _excluded.Add(_target);
                        }
                        else if (_target != null && _target.IsAvailable)
                        {
                            _excluded.Add(_target);
                            SetState(HelperState.Waiting);
                            await RetryAsync(token);
                            continue;
                        }
                        await CollectBatchAsync(token);
                    }
                    finally
                    {
                        if (_target != null)
                            _target.ReleaseReservation(this);
                        _target = null;
                        _batch = null;
                        _attemptedLoot.Clear();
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
                if (_target != null)
                    _target.ReleaseReservation(this);
                if (_movement != null)
                    _movement.Stop();
                SetState(HelperState.Stopped);
                if (_operation == operation)
                    _operation = null;
                operation.Dispose();
                _running = false;
            }
        }
        private async UniTask<bool> HarvestAsync(CancellationToken token)
        {
            _movement.Stop();
            // Facing the resource itself, not the standing point.
            Vector3 direction = _target.transform.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(direction);
            _lastHitTime = Time.time;
            SetState(HelperState.Harvesting);
            try
            {
                while (_target != null && _target.IsAvailable)
                {
                    if (Time.time - _lastHitTime > _missingHitTimeout)
                    {
                        Debug.LogWarning(
                            "Helper: no harvest hit. Check AnimationHit event and Harvest Range.",
                            this);
                        return false;
                    }
                    await UniTask.Delay(100, cancellationToken: token);
                }
                return true;
            }
            finally
            {
                SetState(HelperState.Idle);
            }
        }
        private async UniTask CollectBatchAsync(CancellationToken token)
        {
            if (_batch == null)
                return;
            _attemptedLoot.Clear();
            while (true)
            {
                token.ThrowIfCancellationRequested();
                LootItem next = null;
                float distance = float.PositiveInfinity;
                foreach (LootItem item in _batch.Items)
                {
                    if (item == null || !item.IsAvailable || item.LootType != _type ||
                        _attemptedLoot.Contains(item))
                        continue;
                    float candidate = (item.transform.position - transform.position).sqrMagnitude;
                    if (candidate < distance)
                    {
                        next = item;
                        distance = candidate;
                    }
                }
                if (next == null)
                    return;
                _attemptedLoot.Add(next);
                SetState(HelperState.Collecting);
                LootItem itemToCollect = next;
                HelperMoveResult result = await _movement.MoveToAsync(
                    next.transform, 0.2f, token,
                    () => itemToCollect != null && itemToCollect.IsAvailable);
                if (result == HelperMoveResult.Arrived)
                {
                    SetState(HelperState.Idle);
                    await _collector.TryCollectAsync(next, token);
                }
            }
        }
        private async UniTask ReturnAndDeliverAsync(CancellationToken token)
        {
            while (true)
            {
                token.ThrowIfCancellationRequested();
                // Another collector may have taken all loot before we reached it.
                if (_collector.BackpackStacks.GetAmount(_type) == 0)
                    return;

                if (_trader == null || !_trader.isActiveAndEnabled ||
                    _trader.HelperDeliveryPoint == null)
                {
                    SetState(HelperState.Waiting);
                    await RetryAsync(token);
                    continue;
                }
                SetState(HelperState.Returning);
                HelperMoveResult result = await _movement.MoveToAsync(
                    _trader.HelperDeliveryPoint, 0.2f, token,
                    () => _trader != null && _trader.isActiveAndEnabled);
                if (result != HelperMoveResult.Arrived)
                {
                    SetState(HelperState.Waiting);
                    await RetryAsync(token);
                    continue;
                }
                SetState(HelperState.Delivering);
                await _trader.SellAllAsync(_collector.BackpackStacks, _wallet, _type, token);
                if (_collector.BackpackStacks.GetAmount(_type) == 0)
                    return;
                SetState(HelperState.Waiting);
                await RetryAsync(token);
            }
        }
        private UniTask RetryAsync(CancellationToken token) => UniTask.Delay(
            TimeSpan.FromSeconds(Mathf.Max(0.1f, _retryDelay)), cancellationToken: token);
        private void SetState(HelperState state)
        {
            State = state;
            if (_animator == null)
                return;
            _animator.SetBool(RunParameter, state == HelperState.Moving ||
                                                state == HelperState.Returning ||
                                                state == HelperState.Collecting);
            _animator.SetBool(HarvestParameter, state == HelperState.Harvesting);
        }
    }
}
