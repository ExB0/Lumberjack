using Loot;
using UnityEngine;

namespace Environment
{
    public class Customizer : MonoBehaviour
    {
        [Header("Unload Settings")]
        [SerializeField] private LootType _lootType;
        [SerializeField] private int _requiredAmount = 10;

        public LootType LootType => _lootType;
        public int RequiredAmount => _requiredAmount;
    }
}