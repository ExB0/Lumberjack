using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Loot;
using UI;
using Player;

namespace UnloadingArea
{
    public class Trader : MonoBehaviour
    {
        [Header("Trade Requirements")]
        [SerializeField]
        private List<TraderRequirement> _requirements = new();

        [Header("Animation")]
        [SerializeField] private float _jumpHeight = 2f;
        [SerializeField] private float _duration = 0.3f;
        [SerializeField] private float _betweenItemsDelay = 0.1f;

        [Header("Interaction")]
        [Tooltip("Дистанция, с которой можно взаимодействовать (используется игроком).")]
        [SerializeField] private float _interactDistance = 3f;

        public float InteractDistance => _interactDistance;

        private UnloadingAreaImpacter _unloadingAreaImpacter;
        private TraderRequirementView _requirementView;
        private Coroutine _coroutine;
        private PlayerWallet _playerWallet;

        private void Awake()
        {
            _requirementView = GetComponent<TraderRequirementView>();

            if (_requirementView == null)
                _requirementView = GetComponentInChildren<TraderRequirementView>();
        }

        public void SetPlayerWallet(PlayerWallet playerWallet)
        {
            _playerWallet = playerWallet;
        }

        /// <summary>
        /// Вызывается игроком, когда он навёлся на торговца и начал взаимодействие.
        /// </summary>
        public void StartInteraction(UnloadingAreaImpacter impacter)
        {
            if (impacter == null)
                return;

            if (_unloadingAreaImpacter != null && _unloadingAreaImpacter != impacter)
                StopInteraction();

            _unloadingAreaImpacter = impacter;
            StartTrade();
        }

        /// <summary>
        /// Вызывается игроком, когда взаимодействие прекращено (ушёл, отпустил кнопку и т.д.).
        /// </summary>
        public void StopInteraction()
        {
            _unloadingAreaImpacter = null;

            if (_coroutine != null)
            {
                StopCoroutine(_coroutine);
                _coroutine = null;
            }
        }

        private void StartTrade()
        {
            if (_coroutine != null)
                return;

            if (!HasAnythingToSell())
                return;

            _coroutine = StartCoroutine(TryTrade());
        }

        private IEnumerator TryTrade()
        {
            while (true)
            {
                TraderRequirement requirement = FindNextRequirement();

                if (requirement == null)
                    yield break;

                LootItem item = GetItemFromStack(requirement.LootType);

                if (item == null)
                    break;

                StartItemTradeAnimation(item, requirement);

                yield return new WaitForSeconds(_betweenItemsDelay);
            }

            float timeout = 5f;
            while (AnyItemsInFlight() && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }

            if (timeout <= 0f)
                Debug.LogWarning("[Trader] Timeout waiting for items in flight!");

            _coroutine = null;
        }

        private TraderRequirement FindNextRequirement()
        {
            if (_unloadingAreaImpacter == null)
                return null;

            foreach (var requirement in _requirements)
            {
                if (requirement.IsComplete)
                    continue;

                if (requirement.Remaining <= 0)
                    continue;

                if (HasItemsInBackpack(requirement.LootType))
                    return requirement;
            }

            return null;
        }

        private bool HasAnythingToSell()
        {
            if (_unloadingAreaImpacter == null)
                return false;

            foreach (var requirement in _requirements)
            {
                if (requirement.IsComplete)
                    continue;

                if (requirement.Remaining <= 0)
                    continue;

                if (HasItemsInBackpack(requirement.LootType))
                    return true;
            }

            return false;
        }

        private bool HasItemsInBackpack(LootType lootType)
        {
            var backpack = _unloadingAreaImpacter != null ? _unloadingAreaImpacter.BackpackStacks : null;
            return backpack != null
                   && backpack.TryGetStack(lootType, out ResourceStack stack)
                   && stack.Count > 0;
        }

        private bool AnyItemsInFlight()
        {
            foreach (var requirement in _requirements)
            {
                if (requirement.PendingAmount > 0)
                    return true;
            }

            return false;
        }

        private LootItem GetItemFromStack(LootType lootType)
        {
            BackpackStacks backpack = _unloadingAreaImpacter.BackpackStacks;

            if (backpack == null)
                return null;

            if (!backpack.TryGetStack(lootType, out ResourceStack stack))
                return null;

            LootItem item = stack.Remove();

            if (item == null)
                return null;

            item.transform.SetParent(null);

            backpack.NotifyResourceChanged(lootType);

            if (stack.IsEmpty)
                backpack.RemoveStack(lootType);

            return item;
        }

        private void StartItemTradeAnimation(LootItem item, TraderRequirement requirement)
        {
            requirement.AddPending(item.Amount);

            item.CollectWithAnimation(transform, Vector3.zero, _jumpHeight, _duration,
                () => OnItemTraded(item, requirement));
        }

        private void OnItemTraded(LootItem item, TraderRequirement requirement)
        {
            requirement.ConfirmPending(item.Amount);
            requirement.AddSold(item.Amount);

            int earned = item.Amount * requirement.PricePerUnit;

            if (_playerWallet != null)
                _playerWallet.AddMoney(earned);

            if (_requirementView != null)
                _requirementView.OnItemTraded(item.Amount, earned, _duration);

            Destroy(item.gameObject);
        }

        public void ResetTrader()
        {
            foreach (var requirement in _requirements)
                requirement.ResetState();

            _unloadingAreaImpacter = null;

            if (_coroutine != null)
            {
                StopCoroutine(_coroutine);
                _coroutine = null;
            }
        }
    }
}