using Player;
using UnityEngine;

namespace Tutorial.Tutorial3D
{
    public sealed class TutorialCollectionCondition : ITutorialStepCondition
    {
        private readonly Collector _collector;
        private readonly Loot.LootType _lootType;
        private readonly int _requiredAmount;

        private int _collectedAmount;

        public TutorialCollectionCondition(Collector collector, Loot.LootType lootType, int amount)
        {
            _collector = collector;
            _lootType = lootType;
            _requiredAmount = amount;
            _collector.ItemCollected += OnCollected;
        }

        public bool IsComplete => 
            _collectedAmount >= _requiredAmount;

        public void Dispose()
        {
            if (_collector != null)
            {
                _collector.ItemCollected -= OnCollected;
            }
        }

        private void OnCollected(Loot.LootType type, int amount)
        {
            if (type == _lootType && amount > 0)
            {
                _collectedAmount += Mathf.Min(_requiredAmount - _collectedAmount, amount);
            }
        }
    }
}
