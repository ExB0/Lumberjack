using UnityEngine;

using Loot;
using Player;

namespace Buildings
{
    public static class LootSpend
    {
        public static int GetAvailableAmount(
            BackpackStacks backpack,
            LootType lootType)
        {
            if (backpack == null ||
                !backpack.TryGetStack(lootType, out ResourceStack stack) ||
                stack == null)
            {
                return 0;
            }

            return stack.AvailableAmount;
        }

        public static bool CanAfford(
            BackpackStacks backpack,
            LootType lootType,
            int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            return GetAvailableAmount(backpack, lootType) >= amount;
        }

        public static bool TrySpend(
            BackpackStacks backpack,
            LootType lootType,
            int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            if (backpack == null ||
                !backpack.TryGetStack(lootType, out ResourceStack stack) ||
                stack == null ||
                stack.AvailableAmount < amount)
            {
                return false;
            }

            int remaining = amount;

            while (remaining > 0)
            {
                LootItem item = stack.PeekAvailable();

                if (item == null)
                {
                    backpack.NotifyResourceChanged(lootType);

                    return false;
                }

                int taken = Mathf.Min(item.Amount, remaining);

                item.Consume(taken);
                remaining -= taken;

                if (item.Amount <= 0)
                {
                    stack.Remove(item);

                    Object.Destroy(item.gameObject);
                }
            }

            bool stackIsEmpty = stack.IsEmpty;

            backpack.NotifyResourceChanged(lootType);

            if (stackIsEmpty)
            {
                backpack.RemoveStack(lootType);
            }

            return true;
        }
    }
}
