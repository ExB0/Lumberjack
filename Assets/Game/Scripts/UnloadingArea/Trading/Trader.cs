using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Loot;
using UI;
using Player;

namespace UnloadingArea
{
    public class Trader : LootInteractor
    {
        [Header("Trade Requirements")]
        [SerializeField] private List<TraderRequirement> _requirements = new();

        [Header("Interaction")]
        [Tooltip("Дистанция, с которой можно взаимодействовать (используется игроком).")]
        [SerializeField] private float _interactDistance = 3f;

        public float InteractDistance => _interactDistance;

        private TraderRequirementView _requirementView;
        private PlayerWallet _playerWallet;
        private RewardPool _rewardPool;

        protected override IReadOnlyList<ILootRequirement> Requirements => _requirements;

        private void Awake()
        {
            _requirementView = GetComponent<TraderRequirementView>();

            _requirementView.Bind(_requirements);
        }

        public void StartInteraction(UnloadingAreaImpacter impacter)
        {
            if (impacter == null)
                return;

            if (_playerWallet == null && _rewardPool == null)
            {
                _playerWallet = impacter.PlayerWallet;
                _rewardPool = impacter.RewardPool;

                _requirementView.SetComponents(_playerWallet.RectTransform, _rewardPool);
            }

            if (_unloadingAreaImpacter != null && _unloadingAreaImpacter != impacter)
                StopInteraction();

            _unloadingAreaImpacter = impacter;
            StartTrade();
        }

        public void StopInteraction()
        {
            _unloadingAreaImpacter = null;
            StopInteractionCoroutine();
        }

        public void ResetTrader()
        {
            foreach (var requirement in _requirements)
                requirement.Reset();

            _unloadingAreaImpacter = null;
            StopInteractionCoroutine();
        }

        private void StartTrade()
        {
            if (_coroutine != null)
                return;

            if (TryFindNextAvailableRequirement(out _) == false)
                return;

            _coroutine = StartCoroutine(TryTrade());
        }

        private IEnumerator TryTrade()
        {
            while (true)
            {
                if (TryFindNextAvailableRequirement(out TraderRequirement requirement) == false)
                    yield break;

                LootItem item = GetItemFromStack(requirement.LootType);

                if (item == null)
                    break;

                StartItemAnimation(item, requirement);

                yield return new WaitForSeconds(_betweenItemsDelay);
            }

            yield return WaitForItemsInFlight();

            _coroutine = null;
        }

        private bool TryFindNextAvailableRequirement(out TraderRequirement result)
        {
            result = null;

            if (_unloadingAreaImpacter == null)
                return false;

            foreach (var requirement in _requirements)
            {
                if (IsRequirementAvailable(requirement) == false)
                    continue;

                if (HasItemsInBackpack(requirement.LootType) == false)
                    continue;

                result = requirement;
                return true;
            }

            return false;
        }

        private static bool IsRequirementAvailable(TraderRequirement requirement)
        {
            if (requirement.IsComplete)
                return false;

            if (requirement.Remaining <= 0)
                return false;

            return true;
        }

        protected override void OnItemAnimationComplete(LootItem item, ILootRequirement requirement)
        {
            TraderRequirement traderRequirement = (TraderRequirement)requirement;

            traderRequirement.ConfirmPending(item.Amount);
            traderRequirement.AddSold(item.Amount);

            int earned = item.Amount * traderRequirement.PricePerUnit;

            if (_requirementView != null)
            {
                _requirementView.OnItemTraded(() =>
                    _playerWallet.AddMoney(earned));
            }

            Destroy(item.gameObject);
        }
    }
}