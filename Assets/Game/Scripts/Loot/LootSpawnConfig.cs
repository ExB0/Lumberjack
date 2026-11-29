using System;
using UnityEngine;

namespace Loot
{
    [Serializable]
    public class LootSpawnConfig
    {
        [SerializeField] private LootType _lootType;
        [SerializeField] private LootItem _prefab;

        public LootType LootType => 
            _lootType;

        public LootItem Prefab => 
            _prefab;
    }
}
