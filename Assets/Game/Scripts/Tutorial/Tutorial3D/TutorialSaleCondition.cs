using Loot;
using Player;
using UnloadingArea.Trading;
using UnloadingArea;

namespace Tutorial.Tutorial3D
{
    public sealed class TutorialSaleCondition : ITutorialStepCondition
    {
        private readonly UnloadZone _zone;
        private readonly BackpackStacks _playerBackpack;
        private readonly LootType _lootType;
        private readonly int _requiredAmount;

        private Trader _trader;
        private int _soldAmount;

        public TutorialSaleCondition(
            Trader trader,
            BackpackStacks playerBackpack,
            LootType lootType,
            int requiredAmount,
            UnloadZone zone = null)
        {
            _zone = zone;
            _playerBackpack = playerBackpack;
            _lootType = lootType;
            _requiredAmount = UnityEngine.Mathf.Max(1, requiredAmount);

            if (_zone != null)
            {
                _zone.Loaded += AttachTrader;
            }

            AttachTrader(trader != null ? trader : _zone != null ? _zone.BuiltTrader : null);
        }

        public bool IsComplete =>
            _soldAmount >= _requiredAmount;

        public void Dispose()
        {
            if (_zone != null)
            {
                _zone.Loaded -= AttachTrader;
            }

            if (_trader != null)
            {
                _trader.SaleCommitted -= OnSaleCommitted;
            }

            _trader = null;
        }

        private void AttachTrader(Trader trader)
        {
            if (_trader == trader)
            {
                return;
            }
            if (_trader != null)
            {
                _trader.SaleCommitted -= OnSaleCommitted;
            }

            _trader = trader;

            if (_trader != null)
            {
                _trader.SaleCommitted += OnSaleCommitted;
            }
        }

        private void OnSaleCommitted(
            BackpackStacks sourceBackpack,
            LootType lootType,
            int amount,
            int _)
        {
            if (_playerBackpack == null || sourceBackpack != _playerBackpack || lootType != _lootType || amount <= 0)
            {
                return;
            }

            _soldAmount += UnityEngine.Mathf.Min(_requiredAmount - _soldAmount, amount);
        }
    }
}