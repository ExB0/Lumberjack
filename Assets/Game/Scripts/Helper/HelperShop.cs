using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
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

        private readonly Dictionary<LootType, HelperOffer> OffersByType = new();
        private readonly List<Helper> Helpers = new();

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

        public IReadOnlyList<Helper> PurchasedHelpers => Helpers;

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
            return OffersByType.TryGetValue(
                type,
                out HelperOffer offer)
                ? offer.Price
                : 0;
        }

        public HelperPurchaseState GetState(LootType type)
        {
            if (!OffersByType.TryGetValue(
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

        private static bool IsTraderOpen(
            HelperOffer offer)
        {
            return offer.Trader != null &&
                   offer.Trader.isActiveAndEnabled &&
                   offer.Trader.Supports(offer.Type);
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

            HelperOffer offer = OffersByType[type];

            if (offer.Prefab == null ||
                offer.Trader == null ||
                !offer.Trader.isActiveAndEnabled)
            {
                return false;
            }

            if (!offer.Trader.Supports(type))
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
                OffersByType[type];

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

                offer.Trader.ConfigureRewards(
                    _wallet,
                    _rewardPool);

                offer.Purchased = true;

                Helpers.Add(helper);

                if (_upgrades != null)
                {
                    _upgrades.Register(helper);
                }

                helper.StartWork();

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
                    PurchaseCommitted?.Invoke(type, helper);

                Changed?.Invoke();
            }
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
            OffersByType.Clear();

            bool isValid = true;

            foreach (HelperOffer offer in _offers)
            {
                if (offer == null)
                {
                    isValid = false;

                    continue;
                }

                if (OffersByType.ContainsKey(
                        offer.Type))
                {
                    Debug.LogError(
                        $"HelperShop: duplicate offer type {offer.Type}.",
                        this);

                    isValid = false;

                    continue;
                }

                OffersByType.Add(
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
                     in OffersByType.Values)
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
                     in OffersByType.Values)
            {
                if (offer.BuildingZone == null)
                {
                    continue;
                }

                offer.BuildingZone.Loaded -=
                    offer.BuiltHandler;
            }
        }

        private Helper CreateHelper(
            HelperOffer offer,
            LootType type)
        {
            NavMeshAgent template =
                offer.Prefab.GetComponent<NavMeshAgent>();

            if (template == null ||
                !template.enabled ||
                !offer.Prefab.enabled ||
                !offer.Prefab.gameObject.activeSelf)
            {
                Debug.LogError(
                    "HelperShop: Helper prefab configuration is invalid.",
                    offer.Prefab);

                return null;
            }

            NavMeshQueryFilter filter = new()
            {
                agentTypeID = _navigationSurface != null ? _navigationSurface.agentTypeID : template.agentTypeID,
                areaMask = template.areaMask
            };

            bool positionFound =
                NavMesh.SamplePosition(
                    offer.Trader.HelperSpawnPoint.position,
                    out NavMeshHit hit,
                    _spawnSampleRadius,
                    filter);

            if (!positionFound)
            {
                Debug.LogWarning(
                    "HelperShop: Helper spawn point is outside NavMesh.",
                    offer.Trader);

                return null;
            }

            Transform parent =
                _helpersRoot != null
                    ? _helpersRoot
                    : transform;

            Quaternion rotation = offer.Trader.HelperSpawnPoint.rotation;
            Helper helper = filter.agentTypeID == template.agentTypeID
                ? Instantiate(offer.Prefab, hit.position, rotation, parent)
                : SpawnWithAgentType(offer.Prefab, hit.position, rotation, parent, filter.agentTypeID);

            helper.name = offer.Prefab.name;

            NavMeshAgent agent =
                helper.GetComponent<NavMeshAgent>();

            if (agent == null ||
                !agent.isOnNavMesh ||
                !helper.Initialize(
                    _registry,
                    offer.Trader,
                    _wallet,
                    type))
            {
                Debug.LogError(
                    "HelperShop: Helper prefab configuration is incomplete.",
                    helper);

                Destroy(helper.gameObject);

                return null;
            }

            return helper;
        }

        private Helper SpawnWithAgentType(
            Helper prefab,
            Vector3 position,
            Quaternion rotation,
            Transform parent,
            int agentTypeId)
        {
            // Keep the agent inactive until its type matches the level's baked surface.
            GameObject staging = new GameObject("Helper Spawn");
            staging.SetActive(false);
            staging.transform.SetParent(parent, false);

            try
            {
                Helper helper = Instantiate(prefab, position, rotation, staging.transform);
                helper.GetComponent<NavMeshAgent>().agentTypeID = agentTypeId;
                helper.transform.SetParent(parent, true);
                return helper;
            }
            finally
            {
                Destroy(staging);
            }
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

                Helpers.Remove(helper);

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
            foreach (Helper helper in Helpers)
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
