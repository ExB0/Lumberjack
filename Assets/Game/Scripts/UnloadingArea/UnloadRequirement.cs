using Loot;
using System;
using UnityEngine;

namespace UnloadingArea
{
    [Serializable]
    public class UnloadRequirement : LootRequirementBase
    {
        [SerializeField] private int _requiredAmount = 10;
        private LootType targetLootType;
        private int amountToTake;

        public UnloadRequirement(LootType targetLootType, int amountToTake)
        {
            this.targetLootType = targetLootType;
            this.amountToTake = amountToTake;
        }

        public int RequiredAmount => _requiredAmount;

        public int UnloadedAmount { get; private set; }

        public override bool IsComplete => UnloadedAmount >= _requiredAmount;

        public override int Remaining => CalculateRemaining();

        public void ConfirmUnloaded(int amount)
        {
            base.ConfirmPending(amount);
            UnloadedAmount = Mathf.Min(UnloadedAmount + amount, _requiredAmount);
        }

        public void AddUnloaded(int amount)
        {
            UnloadedAmount = Mathf.Min(UnloadedAmount + amount, _requiredAmount);
        }

        public override void Reset()
        {
            base.Reset();
            UnloadedAmount = 0;
        }

        private int CalculateRemaining()
        {
            int available = _requiredAmount - UnloadedAmount - _pendingAmount;
            return Mathf.Max(0, available);
        }
    }
}