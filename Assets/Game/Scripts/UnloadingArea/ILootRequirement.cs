using Loot;

namespace UnloadingArea
{
    public interface ILootRequirement
    {
        public LootType LootType { get; }

        public int PendingAmount { get; }

        public void AddPending(int amount);
    }
}