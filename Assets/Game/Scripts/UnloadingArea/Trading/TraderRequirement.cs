using System;
using UnityEngine;
using Loot;

namespace UnloadingArea
{
    [Serializable]
    public class TraderRequirement
    {
        [SerializeField] private LootType _lootType;
        [SerializeField] private int _pricePerUnit = 1;

        [Tooltip("—колько единиц максимум можно продать (-1 = без лимита)")]
        [SerializeField] private int _maxAmount = -1;

        [SerializeField] private bool _isComplete;

        private int _soldAmount;
        private int _pendingAmount;

        public LootType LootType => _lootType;
        public int PricePerUnit => _pricePerUnit;
        public int MaxAmount => _maxAmount;
        public int SoldAmount => _soldAmount;
        public int PendingAmount => _pendingAmount;
        public bool IsComplete => _isComplete;

        public bool HasLimit => _maxAmount >= 0;
        public int Remaining => HasLimit ? Mathf.Max(0, _maxAmount - _soldAmount - _pendingAmount) : int.MaxValue;

        public void AddPending(int amount)
        {
            _pendingAmount += amount;
        }

        public void ConfirmPending(int amount)
        {
            _pendingAmount = Mathf.Max(0, _pendingAmount - amount);
        }

        public void AddSold(int amount)
        {
            _soldAmount += amount;

            if (HasLimit && _soldAmount >= _maxAmount)
                _isComplete = true;
        }

        public void ResetState()
        {
            _soldAmount = 0;
            _pendingAmount = 0;
            _isComplete = false;
        }
    }
}