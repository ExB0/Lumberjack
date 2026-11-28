using System;
using UnityEngine;

namespace UnloadingArea.Trading
{
    [Serializable]
    public class TraderRequirement : LootRequirementBase
    {
        [SerializeField] private int _pricePerUnit = 1;

        [SerializeField] private int _maxAmount = -1;

        [SerializeField] private bool _isComplete;

        private int _soldAmount;

        public int PricePerUnit => _pricePerUnit;
        public override bool IsComplete => _isComplete;
        public bool HasLimit => _maxAmount >= 0;
        public override int Remaining => CalculateRemaining();

        public override void Reset()
        {
            base.Reset();
            _soldAmount = 0;
            _isComplete = false;
        }

        public void AddSold(int amount)
        {
            _soldAmount += amount;

            if (HasLimit && _soldAmount >= _maxAmount)
            {
                _isComplete = true;
            }
        }

        private int CalculateRemaining()
        {
            if (HasLimit == false)
            {
                return int.MaxValue;
            }

            int available = _maxAmount - _soldAmount - PendingAmount;

            return Mathf.Max(0, available);
        }
    }
}