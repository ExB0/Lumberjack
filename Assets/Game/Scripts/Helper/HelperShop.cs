using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using Environment;
using GameResources;
using Levels;
using Loot;
using Player;
using Spawners;

namespace Helper
{
    public sealed class HelperShop : MonoBehaviour
    {
        private const float MinimumSpawnSampleRadius = 0.05f;
        private readonly Dictionary<LootType, HelperOffer> _offersByType = new();
        private readonly List<Helper> _helpers = new();

        [SerializeField] private HelperUpgrades _upgrades;

        [SerializeField] private PlayerWallet _wallet;

        [SerializeField] private ResourceRegistry _registry;

        [SerializeField] private LevelCompletionTracker _levelTracker;

        [SerializeField] private RewardPool _rewardPool;

        [SerializeField] private Transform _helpersRoot;

        [SerializeField] private NavMeshSurface _navigationSurface;

        [SerializeField] private List<HelperOffer> _offers = new();

        [SerializeField, Min(MinimumSpawnSampleRadius)] private float _spawnSampleRadius = 0.5f;

        private bool _isPurchasing;
        private bool _isValid;

        public event Action Changed;
        public event Action<LootType, Helper> PurchaseCommitted;

        public IReadOnlyList<Helper> PurchasedHelpers => _helpers;

        private void Awake()
        {
            _isValid = ValidateDependencies();

            if (!BuildOfferLookup())
            {
                _isValid = false;
            }

            if (!_isValid)
            {
                Debug.LogError("HelperShop: assign Wallet, Registry, Level Tracker and use unique offer types.", this);
            }
        }

        private void Start()
        {
            if (!_isValid)
            {
                return;
            }

            foreach (HelperOffer offer in _offersByType.Values)
            {
                if (!offer.StartHired || offer.Purchased || !IsTraderOpen(offer))
                {
                    continue;
                }

                Helper helper = CreateHelper(offer, offer.Type);
                if (helper == null)
                {
                    continue;
                }

                ActivateHelper(offer, helper);
                PurchaseCommitted?.Invoke(offer.Type, helper);
                Changed?.Invoke();
            }
        }

        private void OnEnable()
        {
            SubscribeToServices();
            SubscribeToOffers();

            Changed?.Invoke();
        }

        private void OnDisable()
        {
            UnsubscribeFromServices();
            UnsubscribeFromOffers();

            StopHelpers();
        }

        public int GetPrice(LootType type)
        {
            return _offersByType.TryGetValue(
                type,
                out HelperOffer offer)
                ? offer.Price
                : 0;
        }

        public HelperPurchaseState GetState(LootType type)
        {
            if (!_offersByType.TryGetValue(
                    type,
                    out HelperOffer offer))
            {
                return HelperPurchaseState.Locked;
            }

            if (offer.Purchased)
            {
                return HelperPurchaseState.Purchased;
            }

            return IsTraderOpen(offer)
                ? HelperPurchaseState.Available
                : HelperPurchaseState.Locked;
        }

        public bool CanPurchase(LootType type)
        {
            if (!_isValid ||
                !isActiveAndEnabled ||
                _isPurchasing ||
                Time.timeScale <= 0f ||
                _levelTracker.IsCompleted)
            {
                return false;
            }

            if (GetState(type) !=
                HelperPurchaseState.Available)
            {
                return false;
            }

            HelperOffer offer = _offersByType[type];

            if (offer.Trader == null ||
                !offer.Trader.isActiveAndEnabled)
            {
                return false;
            }

            TradingTable table = offer.Trader.GetComponentInParent<TradingTable>();
            Helper prefab = table != null ? table.HelperPrefab : offer.Prefab;
            if (prefab == null || !offer.Trader.Supports(type))
            {
                return false;
            }

            if (offer.Trader.HelperSpawnPoint == null ||
                offer.Trader.HelperDeliveryPoint == null)
            {
                return false;
            }

            return _wallet.CanAfford(
                offer.Price);
        }

        public bool TryPurchase(LootType type)
        {
            if (!CanPurchase(type))
            {
                return false;
            }

            HelperOffer offer =
                _offersByType[type];

            _isPurchasing = true;

            Helper helper = null;
            bool isPaid = false;
            bool isSuccessful = false;

            try
            {
                helper = CreateHelper(
                    offer,
                    type);

                if (helper == null)
                {
                    return false;
                }

                if (!_wallet.TrySpend(
                        offer.Price))
                {
                    return false;
                }

                isPaid = true;

                ActivateHelper(offer, helper);

                isSuccessful = true;

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(
                    exception,
                    this);

                return false;
            }
            finally
            {
                if (!isSuccessful)
                {
                    RollbackPurchase(
                        offer,
                        helper,
                        isPaid);
                }

                _isPurchasing = false;

                if (isSuccessful)
                {
                    PurchaseCommitted?.Invoke(type, helper);
                }

                Changed?.Invoke();
            }
        }

        private static bool IsTraderOpen(
            HelperOffer offer)
        {
            return offer.Trader != null &&
                   offer.Trader.isActiveAndEnabled &&
                   offer.Trader.Supports(offer.Type);
        }

        private bool ValidateDependencies()
        {
            return _wallet != null &&
                   _registry != null &&
                   _levelTracker != null &&
                   _upgrades != null &&
                   _upgrades.IsConfigured;
        }

        private bool BuildOfferLookup()
        {
            _offersByType.Clear();

            bool isValid = true;

            foreach (HelperOffer offer in _offers)
            {
                if (offer == null)
                {
                    isValid = false;

                    continue;
                }

                if (_offersByType.ContainsKey(
                        offer.Type))
                {
                    Debug.LogError(
                        $"HelperShop: duplicate offer type {offer.Type}.",
                        this);

                    isValid = false;

                    continue;
                }

                _offersByType.Add(
                    offer.Type,
                    offer);

                offer.BuiltHandler =
                    trader =>
                    {
                        offer.Trader = trader;

                        Changed?.Invoke();
                    };
            }

            return isValid;
        }

        private void SubscribeToServices()
        {
            if (_wallet != null)
            {
                _wallet.MoneyChanged +=
                    OnMoneyChanged;
            }

            if (_levelTracker != null)
            {
                _levelTracker.Completed +=
                    OnLevelCompleted;
            }
        }

        private void UnsubscribeFromServices()
        {
            if (_wallet != null)
            {
                _wallet.MoneyChanged -=
                    OnMoneyChanged;
            }

            if (_levelTracker != null)
            {
                _levelTracker.Completed -=
                    OnLevelCompleted;
            }
        }

        private void SubscribeToOffers()
        {
            foreach (HelperOffer offer
                     in _offersByType.Values)
            {
                if (offer.BuildingZone != null)
                {
                    offer.BuildingZone.Loaded +=
                        offer.BuiltHandler;

                    if (offer.BuildingZone.BuiltTrader != null)
                    {
                        offer.Trader =
                            offer.BuildingZone.BuiltTrader;
                    }
                }

                if (offer.AlreadyBuiltTrader != null)
                {
                    offer.Trader =
                        offer.AlreadyBuiltTrader;
                }
            }
        }

        private void UnsubscribeFromOffers()
        {
            foreach (HelperOffer offer
                     in _offersByType.Values)
            {
                if (offer.BuildingZone == null)
                {
                    continue;
                }

                offer.BuildingZone.Loaded -=
                    offer.BuiltHandler;
            }
        }

        private Helper CreateHelper(HelperOffer offer, LootType type)
        {
            Transform parent = _helpersRoot != null ? _helpersRoot : transform;
            int? agentType = _navigationSurface != null ? _navigationSurface.agentTypeID : null;
            HelperSpawnContext context = new(_registry, _wallet, parent, agentType, _spawnSampleRadius);

            TradingTable table = offer.Trader.GetComponentInParent<TradingTable>();
            Helper prefab = table != null ? table.HelperPrefab : offer.Prefab;
            return context.Create(prefab, offer.Trader, type);
        }

        private void ActivateHelper(HelperOffer offer, Helper helper)
        {
            offer.Trader.ConfigureRewards(_wallet, _rewardPool);
            offer.Purchased = true;
            _helpers.Add(helper);
            _upgrades.Register(helper);
            helper.StartWork();
        }

        private void RollbackPurchase(
            HelperOffer offer,
            Helper helper,
            bool isPaid)
        {
            if (helper != null)
            {
                if (_upgrades != null)
                {
                    _upgrades.Unregister(helper);
                }

                _helpers.Remove(helper);

                Destroy(
                    helper.gameObject);
            }

            offer.Purchased = false;

            if (isPaid)
            {
                _wallet.AddMoney(
                    offer.Price);
            }
        }

        private void StopHelpers()
        {
            foreach (Helper helper in _helpers)
            {
                if (helper == null)
                {
                    continue;
                }

                helper.StopWork();
            }

            Changed?.Invoke();
        }

        private void OnMoneyChanged(int amount)
        {
            Changed?.Invoke();
        }

        private void OnLevelCompleted()
        {
            StopHelpers();
        }
    }
}
