using System;
using System.Collections.Generic;
using System.Threading;

using UnityEngine;

using Cysharp.Threading.Tasks;

using Loot;
using Player;
using UI;

namespace UnloadingArea
{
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

        private void Awake()
        {
            _view =
                GetComponent<TraderRequirementView>();

            if (_view != null)
            {
                _view.Bind(_requirements);
            }
        }

        protected override void OnDisable()
        {
            StopInteraction();

            base.OnDisable();
        }

        public bool Supports(LootType lootType)
        {
            return FindRequirement(lootType) != null;
        }

        public void ConfigureRewards(
            PlayerWallet wallet,
            RewardPool rewardPool)
        {
            _hasRewardView =
                _view != null &&
                wallet != null &&
                wallet.RectTransform != null &&
                rewardPool != null;

            if (!_hasRewardView)
            {
                return;
            }

            _view.SetComponents(
                wallet.RectTransform,
                rewardPool);
        }

        public void StartInteraction(
            UnloadingAreaImpacter impacter)
        {
            if (!isActiveAndEnabled ||
                _isPlayerTrading ||
                impacter == null ||
                impacter.PlayerWallet == null)
            {
                return;
            }

            if (!HasSellableItems(impacter))
            {
                return;
            }

            ConfigureRewards(
                impacter.PlayerWallet,
                impacter.RewardPool);

            _playerOperation =
                new CancellationTokenSource();

            PlayerTradeAsync(
                impacter,
                _playerOperation).Forget();
        }

        public void StopInteraction()
        {
            _playerOperation?.Cancel();
        }

        public void ResetTrader()
        {
            StopInteraction();

            foreach (TraderRequirement requirement
                     in _requirements)
            {
                if (requirement == null ||
                    requirement.PendingAmount != 0)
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
            if (wallet == null ||
                backpack == null)
            {
                return 0;
            }

            TraderRequirement requirement =
                FindRequirement(lootType);

            if (requirement == null)
            {
                return 0;
            }

            int soldAmount = 0;

            while (isActiveAndEnabled &&
                   requirement.Remaining > 0 &&
                   backpack.GetAmount(lootType) > 0)
            {
                token.ThrowIfCancellationRequested();

                int amountBefore =
                    backpack.GetAmount(lootType);

                bool transferred =
                    await TransferOneAsync(
                        backpack,
                        requirement,
                        wallet,
                        token);

                if (!transferred)
                {
                    break;
                }

                int amountAfter =
                    backpack.GetAmount(lootType);

                soldAmount += Mathf.Max(
                    0,
                    amountBefore - amountAfter);

                float delay = Mathf.Max(
                    MinimumTransferDelay,
                    BetweenItemsDelay);

                await UniTask.Delay(
                    TimeSpan.FromSeconds(delay),
                    cancellationToken: token);
            }

            return soldAmount;
        }

        protected override bool CanCommit(
            PlayerWallet wallet)
        {
            return wallet != null;
        }

        protected override void OnAccepted(
            LootRequirementBase requirement,
            int amount,
            PlayerWallet wallet)
        {
            if (requirement is not TraderRequirement
                traderRequirement)
            {
                return;
            }

            traderRequirement.AddSold(amount);

            long reward =
                (long)amount *
                Mathf.Max(
                    0,
                    traderRequirement.PricePerUnit);

            int earnedMoney =
                (int)Math.Min(
                    reward,
                    int.MaxValue);

            wallet.AddMoney(earnedMoney);

            if (_hasRewardView &&
                _view != null)
            {
                _view.OnItemTraded(null);
            }
        }

        private async UniTask PlayerTradeAsync(
            UnloadingAreaImpacter impacter,
            CancellationTokenSource operation)
        {
            _isPlayerTrading = true;

            CancellationToken token =
                operation.Token;

            try
            {
                await UniTask.Yield(
                    PlayerLoopTiming.Update,
                    token);

                foreach (TraderRequirement requirement
                         in _requirements)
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

                    await SellAllAsync(
                        impacter.BackpackStacks,
                        impacter.PlayerWallet,
                        requirement.LootType,
                        token);
                }
            }
            catch (OperationCanceledException)
                when (token.IsCancellationRequested)
            {
            }
            finally
            {
                if (_playerOperation == operation)
                {
                    _playerOperation = null;
                }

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

            UniTaskCompletionSource<bool> completionSource =
                new UniTaskCompletionSource<bool>();

            using CancellationTokenRegistration registration =
                token.Register(
                    () =>
                    {
                        bool cancelled =
                            completionSource.TrySetCanceled(token);

                        if (cancelled)
                        {
                            CancelTransfer();
                        }
                    });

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

            return await completionSource.Task;
        }

        private TraderRequirement FindRequirement(
            LootType lootType)
        {
            foreach (TraderRequirement requirement
                     in _requirements)
            {
                if (requirement != null &&
                    requirement.LootType == lootType)
                {
                    return requirement;
                }
            }

            return null;
        }

        private bool HasSellableItems(
            UnloadingAreaImpacter impacter)
        {
            foreach (TraderRequirement requirement
                     in _requirements)
            {
                if (requirement == null ||
                    requirement.Remaining <= 0)
                {
                    continue;
                }

                int amount =
                    impacter.BackpackStacks.GetAmount(
                        requirement.LootType);

                if (amount > 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}