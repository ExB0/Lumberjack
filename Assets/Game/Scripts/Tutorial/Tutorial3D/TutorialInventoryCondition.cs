using Player;

namespace Tutorial.Tutorial3D
{
    public sealed class TutorialInventoryCondition : ITutorialStepCondition
    {
        private readonly BackpackStacks _backpack;
        private readonly Loot.LootType _lootType;
        private readonly int _amount;

        public TutorialInventoryCondition(BackpackStacks backpack, Loot.LootType lootType, int amount)
        {
            _backpack = backpack;
            _lootType = lootType;
            _amount = amount;
        }

        public bool IsComplete => _backpack != null && _backpack.GetAmount(_lootType) >= _amount;
        public void Dispose()
        {
        }
    }
}
