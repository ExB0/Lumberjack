using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Loot;
using Player;
using UnloadingArea.Trading;

namespace Helper
{
    internal sealed class HelperHauling
    {
        private readonly HelperMovement _movement;
        private readonly Collector _collector;
        private readonly Trader _trader;
        private readonly PlayerWallet _wallet;
        private readonly LootType _lootType;
        private readonly float _approachDistance;
        private readonly Action<HelperState> _setState;
        private readonly Func<CancellationToken, UniTask> _retry;

        public HelperHauling(
            HelperMovement movement,
            Collector collector,
            Trader trader,
            PlayerWallet wallet,
            LootType lootType,
            float approachDistance,
            Action<HelperState> setState,
            Func<CancellationToken, UniTask> retry)
        {
            _movement = movement;
            _collector = collector;
            _trader = trader;
            _wallet = wallet;
            _lootType = lootType;
            _approachDistance = approachDistance;
            _setState = setState;
            _retry = retry;
        }

        public async UniTask CollectBatchAsync(ResourceLootBatch batch, CancellationToken token)
        {
            if (batch == null)
            {
                return;
            }

            HashSet<LootItem> attempted = new();

            BackpackStacks backpack = _collector.BackpackStacks;

            while (!token.IsCancellationRequested)
            {
                LootItem lootItem = FindNearestAvailableLoot(batch, attempted);

                if (lootItem == null)
                {
                    return;
                }

                if (lootItem.Amount > backpack.Capacity)
                {
                    attempted.Add(lootItem);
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
                        await _retry(token);
                    }

                    continue;
                }

                attempted.Add(lootItem);

                _setState(HelperState.Collecting);

                HelperMoveResult moveResult = await _movement.MoveToAsync(
                    lootItem.transform,
                    _approachDistance,
                    token,
                    () => lootItem != null && lootItem.IsAvailable);

                if (moveResult != HelperMoveResult.Arrived)
                {
                    continue;
                }

                _setState(HelperState.Idle);

                await CollectLootAsync(lootItem, token);
            }

            token.ThrowIfCancellationRequested();
        }

        public async UniTask ReturnAndDeliverAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                token.ThrowIfCancellationRequested();

                int carriedAmount = _collector.BackpackStacks.GetAmount(_lootType);

                if (carriedAmount <= 0)
                {
                    return;
                }

                if (_trader == null || !_trader.isActiveAndEnabled || _trader.HelperDeliveryPoint == null)
                {
                    _setState(HelperState.Waiting);

                    await _retry(token);

                    continue;
                }

                _setState(HelperState.Returning);

                HelperMoveResult moveResult = await _movement.MoveToAsync(
                    _trader.HelperDeliveryPoint,
                    _approachDistance,
                    token,
                    IsTraderAvailable);

                if (moveResult != HelperMoveResult.Arrived)
                {
                    _setState(HelperState.Waiting);

                    await _retry(token);

                    continue;
                }

                _setState(HelperState.Delivering);

                await _trader.SellAllAsync(_collector.BackpackStacks, _wallet, _lootType, token);

                if (_collector.BackpackStacks.GetAmount(_lootType) <= 0)
                {
                    return;
                }

                _setState(HelperState.Waiting);

                await _retry(token);
            }
        }

        private bool IsTraderAvailable() => _trader != null && _trader.isActiveAndEnabled;

        private async UniTask<bool> CollectLootAsync(LootItem lootItem, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            UniTaskCompletionSource<bool> completionSource = new();

            using var registration = token.Register(() => completionSource.TrySetCanceled(token));

            bool started = _collector.TryCollect(lootItem, success => completionSource.TrySetResult(success));

            if (!started)
            {
                completionSource.TrySetResult(false);
            }

            return await completionSource.Task;
        }

        private LootItem FindNearestAvailableLoot(ResourceLootBatch batch, HashSet<LootItem> attempted)
        {
            LootItem nearestLoot = null;

            float nearestSquaredDistance = float.PositiveInfinity;

            foreach (LootItem lootItem in batch.Items)
            {
                if (lootItem == null || !lootItem.IsAvailable || lootItem.LootType != _lootType ||
                    attempted.Contains(lootItem))
                {
                    continue;
                }

                float squaredDistance = (lootItem.transform.position - _movement.transform.position).sqrMagnitude;

                if (squaredDistance >= nearestSquaredDistance)
                {
                    continue;
                }

                nearestSquaredDistance = squaredDistance;

                nearestLoot = lootItem;
            }

            return nearestLoot;
        }
    }
}