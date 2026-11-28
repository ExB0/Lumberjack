using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;
using Loot;
using Player;
using UI;
using Spawners;

namespace UnloadingArea.Trading
{
    [RequireComponent(typeof(TraderRequirementView))]
    public class Trader : LootInteractor
    {
        private const float MinimumTransferDelay = 0.01f;

        [Header("Requirements")]
        [SerializeField] private List<TraderRequirement> _requirements = new();

        [Header("Interaction")]
        [SerializeField, Min(0f)] private float _interactDistance = 3f;

        [Header("Helper")]
        [SerializeField] private Transform _helperSpawnPoint;
        [SerializeField] private Transform _helperDeliveryPoint;

        private TraderRequirementView _view;
        private CancellationTokenSource _playerOperation;
        private bool _isPlayerTrading;
        private bool _hasRewardView;

        public float InteractDistance => _interactDistance;
        public Transform HelperSpawnPoint => _helperSpawnPoint;
        public Transform HelperDeliveryPoint => _helperDeliveryPoint;
        public event Action<BackpackStacks, LootType, int, int> SaleCommitted;

        private bool HasView => _view != null;

        private void Awake()
        {
            _view = GetComponent<TraderRequirementView>();

            if (HasView)
            {
                _view.Bind(_requirements);
            }
        }

        protected override void OnDisable()
        {
            StopInteraction();

            base.OnDisable();
        }

        public bool Supports(LootType lootType) =>
            FindRequirement(lootType) != null;

        public void ConfigureRewards(PlayerWallet wallet, RewardPool rewardPool)
        {
            _hasRewardView = HasView && wallet != null && wallet.RectTransform != null && rewardPool != null;

            if (!_hasRewardView)
            {
                return;
            }

            _view.SetComponents(wallet.RectTransform, rewardPool);
        }

        public void StartInteraction(UnloadingAreaImpacter impacter)
        {
            if (!isActiveAndEnabled || _isPlayerTrading)
            {
                return;
            }

            if (impacter == null || impacter.PlayerWallet == null)
            {
                return;
            }

            if (!HasSellableItems(impacter))
            {
                return;
            }

            ConfigureRewards(impacter.PlayerWallet, impacter.RewardPool);

            _playerOperation = new CancellationTokenSource();

            PlayerTradeAsync(impacter, _playerOperation).Forget();
        }

        public void StopInteraction() => 
            _playerOperation?.Cancel();

        public void ResetTrader()
        {
            StopInteraction();

            foreach (TraderRequirement requirement in _requirements)
            {
                if (requirement == null || requirement.PendingAmount != 0)
                {
                    continue;
                }

                requirement.Reset();
            }
        }

        public async UniTask<int> SellAllAsync(
    BackpackStacks backpack,
    PlayerWallet wallet,
    LootType lootType,
    CancellationToken token)
        {
            if (wallet == null || backpack == null)
            {
                return 0;
            }

            TraderRequirement requirement = FindRequirement(lootType);

            if (requirement == null)
            {
                return 0;
            }

            int amountBefore = backpack.GetAmount(lootType);

            while (CanSell(requirement, backpack, lootType))
            {
                token.ThrowIfCancellationRequested();

                bool started = TryTransferOne(backpack, requirement, wallet, null);

                if (!started)
                {
                    break;
                }

                await UniTask.Delay(
                    TimeSpan.FromSeconds(TransferDelay),
                    cancellationToken: token);
            }

            await UniTask.WaitUntil(() => !HasActiveTransfers, cancellationToken: token);

            int amountAfter = backpack.GetAmount(lootType);

            return Mathf.Max(0, amountBefore - amountAfter);
        }

        protected override bool CanCommit(PlayerWallet wallet) => 
            wallet != null;

        protected override void OnAccepted(
            LootRequirementBase requirement,
            int amount,
            PlayerWallet wallet)
        {
            if (requirement is not TraderRequirement traderRequirement)
            {
                return;
            }

            traderRequirement.AddSold(amount);

            wallet.AddMoney(CalculateReward(amount, traderRequirement.PricePerUnit));

            if (_hasRewardView && HasView)
            {
                _view.OnItemTraded(null);
            }
        }

        protected override void OnTransferCommitted(
            BackpackStacks backpack,
            LootRequirementBase requirement,
            int amount,
            PlayerWallet wallet)
        {
            if (requirement is not TraderRequirement traderRequirement || amount <= 0)
            {
                return;
            }

            SaleCommitted?.Invoke(
                backpack,
                traderRequirement.LootType,
                amount,
                CalculateReward(amount, traderRequirement.PricePerUnit));
        }

        private async UniTask PlayerTradeAsync(
            UnloadingAreaImpacter impacter,
            CancellationTokenSource operation)
        {
            _isPlayerTrading = true;

            CancellationToken token = operation.Token;

            try
            {
                await UniTask.Yield(PlayerLoopTiming.Update, token);

                foreach (TraderRequirement requirement in _requirements)
                {
                    token.ThrowIfCancellationRequested();

                    if (impacter == null)
                    {
                        return;
                    }

                    if (requirement == null)
                    {
                        continue;
                    }

                    await SellAllAsync(impacter.BackpackStacks, impacter.PlayerWallet, requirement.LootType, token);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
            finally
            {
                if (_playerOperation == operation) _playerOperation = null;

                operation.Dispose();

                _isPlayerTrading = false;
            }
        }

        private async UniTask<bool> TransferOneAsync(
            BackpackStacks backpack,
            LootRequirementBase requirement,
            PlayerWallet wallet,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            UniTaskCompletionSource<bool> completionSource = new();

            using CancellationTokenRegistration registration = token.Register(() =>
                completionSource.TrySetCanceled(token));

            bool started = TryTransferOne(
                backpack,
                requirement,
                wallet,
                success =>
                completionSource.TrySetResult(success));

            if (!started)
            {
                completionSource.TrySetResult(false);
            }

            try
            {
                return await completionSource.Task;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return false;
            }
        }

        private TraderRequirement FindRequirement(LootType lootType)
        {
            foreach (TraderRequirement requirement in _requirements)
            {
                if (requirement != null && requirement.LootType == lootType)
                {
                    return requirement;
                }
            }

            return null;
        }

        private bool HasSellableItems(UnloadingAreaImpacter impacter)
        {
            foreach (TraderRequirement requirement in _requirements)
            {
                if (requirement == null || requirement.Remaining <= 0)
                {
                    continue;
                }

                if (impacter.BackpackStacks.GetAmount(requirement.LootType) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private bool CanSell(
            TraderRequirement requirement,
            BackpackStacks backpack,
            LootType lootType)
        {
            return isActiveAndEnabled &&
                   requirement.Remaining > 0 &&
                   backpack.GetAmount(lootType) > 0;
        }

        private float TransferDelay => Mathf.Max(MinimumTransferDelay, BetweenItemsDelay);

        private static int CalculateReward(int amount, int pricePerUnit)
        {
            long reward = (long)amount * Mathf.Max(0, pricePerUnit);

            return (int)Math.Min(reward, int.MaxValue);
        }
    }
}