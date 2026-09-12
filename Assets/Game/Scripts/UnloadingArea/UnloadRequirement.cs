using System;
using Loot;
using UnityEngine;

namespace UnloadingArea
{
    [Serializable]
    public class UnloadRequirement
    {
        [SerializeField] private LootType _lootType;
        [SerializeField] private int _requiredAmount = 10;

        public LootType LootType => _lootType;
        public int RequiredAmount => _requiredAmount;
        public int UnloadedAmount { get; private set; }
        public int UnloadingAmount { get; private set; }

        public int TotalAmount => UnloadedAmount + UnloadingAmount;
        public bool IsComplete => UnloadedAmount >= _requiredAmount;
        public bool CanAcceptMore => TotalAmount < _requiredAmount;
        public int Remaining => Mathf.Max(0, _requiredAmount - UnloadedAmount);

        public void AddUnloading(int amount) => UnloadingAmount += amount;

        public void ConfirmUnloaded(int amount)
        {
            UnloadingAmount -= amount;
            UnloadedAmount = Mathf.Min(UnloadedAmount + amount, _requiredAmount);
        }

        public void Reset()
        {
            UnloadedAmount = 0;
            UnloadingAmount = 0;
        }
    }
}