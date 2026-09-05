using Player;
using UnityEngine;

namespace Loot
{
    public class LootItem : MonoBehaviour
    {
        [SerializeField] private LootType _lootType;
        [SerializeField] private int _amount = 1;

        public LootType LootType => _lootType;
        public int Amount => _amount;

        public void Init(LootType lootType, int amount)
        {
            _lootType = lootType;
            _amount = amount;
        }

        public void Collect(Collector collector)
        {
            Debug.Log($"Collected {_lootType}: {_amount}");

            Destroy(gameObject);
        }
    }
}