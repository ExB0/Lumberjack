using System;
using Loot;
using UnityEngine;
using UnloadingArea;
using UnloadingArea.Trading;

namespace Helper
{
    [Serializable]
    public sealed class HelperOffer
    {
        private const int MinimumPrice = 0;

        [SerializeField] private LootType _type;
        [SerializeField]
        [Tooltip("Prefab used for traders without a TradingTable.")]
        private Helper _prefab;
        [SerializeField]
        [Min(MinimumPrice)]
        private int _price = 100;
        [SerializeField] private UnloadZone _buildingZone;
        [SerializeField] private Trader _alreadyBuiltTrader;
        [SerializeField] private bool _startHired;

        public LootType Type => _type;
        public Helper Prefab => _prefab;
        public int Price => Mathf.Max(MinimumPrice, _price);
        public UnloadZone BuildingZone => _buildingZone;
        public Trader AlreadyBuiltTrader => _alreadyBuiltTrader;
        public bool StartHired => _startHired;

        public Trader Trader { get; internal set; }

        public bool Purchased { get; internal set; }

        internal Action<Trader> BuiltHandler { get; set; }
    }
}