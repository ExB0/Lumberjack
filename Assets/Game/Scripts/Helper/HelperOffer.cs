using System;
using Loot;
using UnloadingArea;
using UnityEngine;

namespace Helpers
{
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
}
