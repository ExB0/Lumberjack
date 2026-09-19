using System;
using System.Collections.Generic;
using GameResources;
using Levels;
using Loot;
using Player;
using UI;
using UnloadingArea;
using UnityEngine;
using UnityEngine.AI;
namespace Helpers
{
    public enum HelperPurchaseState
    {
        Locked,
        Available,
        Purchased
    }

    [Serializable]
    public sealed class HelperOffer
    {
        [SerializeField]
        private LootType _type;
        [SerializeField]
        private Helper _prefab;
        [SerializeField, Min(0)]
        private int _price = 100;
        [SerializeField]
        private UnloadZone _buildingZone;
        [SerializeField]
        private Trader _alreadyBuiltTrader;
        public LootType Type => _type;
        public Helper Prefab => _prefab;
        public int Price => Mathf.Max(0, _price);
        public UnloadZone BuildingZone => _buildingZone;
        public Trader AlreadyBuiltTrader => _alreadyBuiltTrader;
        public Trader Trader { get; internal set; }
        public bool Purchased { get; internal set; }
        internal Action<Trader> BuiltHandler;
    }

    public sealed class HelperShop : MonoBehaviour
    {
        [SerializeField]
        private PlayerWallet _wallet;
        [SerializeField]
        private ResourceRegistry _registry;
        [SerializeField]
        private LevelCompletionTracker _levelTracker;
        [SerializeField]
        private RewardPool _rewardPool;
        [SerializeField]
        private Transform _helpersRoot;
        [SerializeField]
        private List<HelperOffer> _offers = new();
        [SerializeField, Min(0.05f)]
        private float _spawnSampleRadius = 0.5f;
        private readonly Dictionary<LootType, HelperOffer> _byType = new();
        private readonly List<Helper> _helpers = new();
        private bool _purchasing;
        private bool _valid;
        public event Action Changed;
        private void Awake()
        {
            _valid = _wallet != null && _registry != null && _levelTracker != null;
            foreach (HelperOffer offer in _offers)
            {
                if (offer == null || _byType.ContainsKey(offer.Type))
                {
                    _valid = false;
                    continue;
                }
                _byType.Add(offer.Type, offer);
                offer.BuiltHandler = trader =>
                {
                    offer.Trader = trader;
                    Changed?.Invoke();
                };
            }
            if (!_valid)
                Debug.LogError(
                    "HelperShop: assign Wallet, Registry, Level Tracker; use unique offer types.",
                    this);
        }
        private void OnEnable()
        {
            if (_wallet != null)
                _wallet.MoneyChanged += OnMoneyChanged;
            if (_levelTracker != null)
                _levelTracker.Completed += OnLevelCompleted;
            foreach (HelperOffer offer in _byType.Values)
            {
                if (offer.BuildingZone != null)
                {
                    offer.BuildingZone.TraderBuilt += offer.BuiltHandler;
                    if (offer.BuildingZone.BuiltTrader != null)
                        offer.Trader = offer.BuildingZone.BuiltTrader;
                }
                if (offer.AlreadyBuiltTrader != null)
                    offer.Trader = offer.AlreadyBuiltTrader;
            }
            Changed?.Invoke();
        }
        private void OnDisable()
        {
            if (_wallet != null)
                _wallet.MoneyChanged -= OnMoneyChanged;
            if (_levelTracker != null)
                _levelTracker.Completed -= OnLevelCompleted;
            foreach (HelperOffer offer in _byType.Values)
                if (offer.BuildingZone != null)
                    offer.BuildingZone.TraderBuilt -= offer.BuiltHandler;
            OnLevelCompleted();
        }
        public int GetPrice(LootType type) => _byType.TryGetValue(type, out HelperOffer offer)
                                                  ? offer.Price
                                                  : 0;
        public HelperPurchaseState GetState(LootType type)
        {
            if (!_byType.TryGetValue(type, out HelperOffer offer))
                return HelperPurchaseState.Locked;
            if (offer.Purchased)
                return HelperPurchaseState.Purchased;
            return offer.Trader != null && offer.Trader.isActiveAndEnabled
                       ? HelperPurchaseState.Available
                       : HelperPurchaseState.Locked;
        }
        public bool CanPurchase(LootType type)
        {
            if (!_valid || !isActiveAndEnabled || _purchasing || Time.timeScale <= 0f ||
                _levelTracker.IsCompleted || GetState(type) != HelperPurchaseState.Available)
                return false;
            HelperOffer offer = _byType[type];
            return offer.Prefab != null && offer.Trader.Supports(type) &&
                   offer.Trader.HelperSpawnPoint != null &&
                   offer.Trader.HelperDeliveryPoint != null && _wallet.CanAfford(offer.Price);
        }
        public bool TryPurchase(LootType type)
        {
            if (!CanPurchase(type))
                return false;
            HelperOffer offer = _byType[type];
            NavMeshAgent template = offer.Prefab.GetComponent<NavMeshAgent>();
            if (template == null || !template.enabled || !offer.Prefab.enabled ||
                !offer.Prefab.gameObject.activeSelf)
                return false;
            NavMeshQueryFilter filter =
                new() { agentTypeID = template.agentTypeID, areaMask = template.areaMask };
            if (!NavMesh.SamplePosition(offer.Trader.HelperSpawnPoint.position, out NavMeshHit hit,
                                        _spawnSampleRadius, filter))
            {
                Debug.LogWarning("Helper spawn point is outside NavMesh.", offer.Trader);
                return false;
            }
            _purchasing = true;
            Helper helper = null;
            bool paid = false;
            bool success = false;
            try
            {
                helper =
                    Instantiate(offer.Prefab, hit.position, offer.Trader.HelperSpawnPoint.rotation,
                                _helpersRoot != null ? _helpersRoot : transform);
                NavMeshAgent agent = helper.GetComponent<NavMeshAgent>();
                if (!agent.isOnNavMesh ||
                    !helper.Initialize(_registry, offer.Trader, _wallet, type))
                {
                    Debug.LogError("Helper prefab configuration is incomplete.", helper);
                    return false;
                }
                if (!_wallet.TrySpend(offer.Price))
                    return false;
                paid = true;
                offer.Trader.ConfigureRewards(_wallet, _rewardPool);
                offer.Purchased = true;
                _helpers.Add(helper);
                helper.StartWork();
                success = true;
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                return false;
            }
            finally
            {
                if (!success)
                {
                    if (helper != null)
                    {
                        _helpers.Remove(helper);
                        Destroy(helper.gameObject);
                    }
                    offer.Purchased = false;
                    if (paid)
                        _wallet.AddMoney(offer.Price);
                }
                _purchasing = false;
                Changed?.Invoke();
            }
        }
        private void OnMoneyChanged(int amount) => Changed?.Invoke();
        private void OnLevelCompleted()
        {
            foreach (Helper helper in _helpers)
                if (helper != null)
                    helper.StopWork();
            Changed?.Invoke();
        }
    }
}
