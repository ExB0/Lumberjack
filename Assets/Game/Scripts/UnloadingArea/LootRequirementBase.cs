using System;
using Loot;
using UnityEngine;

namespace UnloadingArea
{
    [Serializable]
    public abstract class LootRequirementBase : ILootRequirement
    {
        [SerializeField] private LootType _lootType;

        [SerializeField] private int _pendingAmount;

        public abstract bool IsComplete { get; }
        public abstract int Remaining { get; }

        public LootType LootType
        {
            get => _lootType;
            protected set => _lootType = value;
        }

        public int PendingAmount => _pendingAmount;

        public virtual void Reset()
        {
            _pendingAmount = 0;
        }

        public virtual void AddPending(int amount)
        {
            _pendingAmount += amount;
        }

        public virtual void ConfirmPending(int amount)
        {
            _pendingAmount = Mathf.Max(0, _pendingAmount - amount);
        }
    }
}