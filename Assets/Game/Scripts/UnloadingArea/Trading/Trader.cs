using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Loot;
using Player;
using UI;
using UnityEngine;
namespace UnloadingArea
{
    public class Trader : LootInteractor
    {
        [SerializeField]
        private List<TraderRequirement> _requirements = new();
        [SerializeField]
        private float _interactDistance = 3f;
        [SerializeField]
        private Transform _helperSpawnPoint;
        [SerializeField]
        private Transform _helperDeliveryPoint;
        private TraderRequirementView _view;
        private CancellationTokenSource _playerOperation;
        private bool _playerRunning;
        private bool _hasRewardView;
        public float InteractDistance => _interactDistance;
        public Transform HelperSpawnPoint => _helperSpawnPoint;
        public Transform HelperDeliveryPoint => _helperDeliveryPoint;
        private void Awake()
        {
            _view = GetComponent<TraderRequirementView>();
            if (_view != null)
                _view.Bind(_requirements);
        }
        protected override void OnDisable()
        {
            StopInteraction();
            base.OnDisable();
        }
        public bool Supports(LootType type) => FindRequirement(type) != null;
        private TraderRequirement FindRequirement(LootType type)
        {
            foreach (TraderRequirement r in _requirements)
                if (r != null && r.LootType == type)
                    return r;
            return null;
        }
        public void ConfigureRewards(PlayerWallet wallet, RewardPool pool)
        {
            _hasRewardView =
                _view != null && wallet != null && wallet.RectTransform != null && pool != null;
            if (_hasRewardView)
                _view.SetComponents(wallet.RectTransform, pool);
        }
        public void StartInteraction(UnloadingAreaImpacter impacter)
        {
            if (!isActiveAndEnabled || _playerRunning || impacter == null ||
                impacter.PlayerWallet == null)
                return;
            bool hasItems = false;
            foreach (TraderRequirement r in _requirements)
                if (r != null && r.Remaining > 0 &&
                    impacter.BackpackStacks.GetAmount(r.LootType) > 0)
                {
                    hasItems = true;
                    break;
                }
            if (!hasItems)
                return;
            ConfigureRewards(impacter.PlayerWallet, impacter.RewardPool);
            _playerOperation = new CancellationTokenSource();
            PlayerTradeAsync(impacter, _playerOperation).Forget();
        }
        public void StopInteraction()
        {
            _playerOperation?.Cancel();
        }
        public void ResetTrader()
        {
            StopInteraction();
            foreach (TraderRequirement r in _requirements)
                if (r != null && r.PendingAmount == 0)
                    r.Reset();
        }
        private async UniTask PlayerTradeAsync(UnloadingAreaImpacter impacter,
                                               CancellationTokenSource operation)
        {
            _playerRunning = true;
            try
            {
                // Yield once so an empty backpack does not create a fully synchronous loop.
                await UniTask.Yield(PlayerLoopTiming.Update, operation.Token);
                foreach (TraderRequirement r in _requirements)
                {
                    operation.Token.ThrowIfCancellationRequested();
                    if (impacter == null)
                        return;
                    if (r != null)
                        await SellAllAsync(impacter.BackpackStacks, impacter.PlayerWallet,
                                           r.LootType, operation.Token);
                }
            }
            catch (OperationCanceledException) when (operation.IsCancellationRequested)
            {
            }
            finally
            {
                if (_playerOperation == operation)
                    _playerOperation = null;
                operation.Dispose();
                _playerRunning = false;
            }
        }
        public async UniTask<int> SellAllAsync(BackpackStacks backpack, PlayerWallet wallet,
                                               LootType type, CancellationToken token)
        {
            int sold = 0;
            TraderRequirement r = FindRequirement(type);
            if (wallet == null || r == null || backpack == null)
                return 0;
            while (isActiveAndEnabled && r.Remaining > 0 && backpack.GetAmount(type) > 0)
            {
                token.ThrowIfCancellationRequested();
                int before = backpack.GetAmount(type);
                if (!await TransferOneAsync(backpack, r, wallet, token))
                    break;
                sold += Mathf.Max(0, before - backpack.GetAmount(type));
                await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0.01f, _betweenItemsDelay)),
                                    cancellationToken: token);
            }
            return sold;
        }
        protected override bool CanCommit(PlayerWallet wallet) => wallet != null;
        protected override void OnAccepted(LootRequirementBase requirement, int amount,
                                           PlayerWallet wallet)
        {
            TraderRequirement r = (TraderRequirement)requirement;
            r.AddSold(amount);
            int earned = (int)Math.Min((long)amount * Mathf.Max(0, r.PricePerUnit), int.MaxValue);
            if (wallet != null)
                wallet.AddMoney(earned);
            if (_hasRewardView && _view != null)
                _view.OnItemTraded(() =>
                                   {});
        }
    }
}
