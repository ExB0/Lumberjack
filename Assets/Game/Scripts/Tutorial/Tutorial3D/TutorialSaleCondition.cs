using Loot;
using Player;
using UnloadingArea.Trading;

namespace Tutorial.Tutorial3D
{
    public sealed class TutorialSaleCondition : ITutorialStepCondition
    {
        private readonly Trader _trader;
        private readonly BackpackStacks _playerBackpack;
        private readonly LootType _lootType;
        private readonly int _requiredAmount;
        private int _soldAmount;

        public TutorialSaleCondition(
            Trader trader,
            BackpackStacks playerBackpack,
            LootType lootType,
            int requiredAmount)
        {
            _trader = trader;
            _playerBackpack = playerBackpack;
            _lootType = lootType;
            _requiredAmount = UnityEngine.Mathf.Max(1, requiredAmount);

            if (_trader != null)
                _trader.SaleCommitted += OnSaleCommitted;
        }

        public bool IsComplete => _soldAmount >= _requiredAmount;

        public void Dispose()
        {
            if (_trader != null)
                _trader.SaleCommitted -= OnSaleCommitted;
        }

        private void OnSaleCommitted(
            BackpackStacks sourceBackpack,
            LootType lootType,
            int amount,
            int _)
        {
            if (sourceBackpack != _playerBackpack || lootType != _lootType || amount <= 0)
                return;

            _soldAmount = UnityEngine.Mathf.Min(
                _requiredAmount,
                _soldAmount + amount);
        }
    }
}
