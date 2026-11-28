using Helper;
using Loot;
using Player;
using Spawners;
using UnityEngine;
using UnloadingArea.Trading;

namespace Environment
{
    [RequireComponent(typeof(UnitSwitcher))]
    public sealed class TradingTable : MonoBehaviour
    {
        [SerializeField] private Helper.Helper _helperPrefab;

        private GameObject _traderInstance;
        private PlayerWallet _wallet;
        private RewardPool _rewardPool;

        public Trader Trader { get; private set; }
        public Helper.Helper HelperPrefab => _helperPrefab;

        public void ConfigureRewards(PlayerWallet wallet, RewardPool rewardPool)
        {
            _wallet = wallet;
            _rewardPool = rewardPool;
            if (Trader != null)
            {
                Trader.ConfigureRewards(wallet, rewardPool);
            }
        }

        public GameObject CreateTrader(Transform spawnPoint)
        {
            if (_traderInstance != null)
            {
                return _traderInstance;
            }

            _traderInstance = GetComponent<UnitSwitcher>().Create(spawnPoint, transform);
            if (_traderInstance == null)
            {
                return null;
            }

            Trader = _traderInstance.GetComponentInChildren<Trader>(true);
            if (Trader != null)
            {
                Trader.ConfigureRewards(_wallet, _rewardPool);
            }

            return _traderInstance;
        }

        public Helper.Helper CreateHelper(HelperSpawnContext context, LootType type)
        {
            return context.Create(_helperPrefab, Trader, type);
        }
    }
}
