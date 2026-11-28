using System.Collections.Generic;

namespace Loot
{
    public sealed class ResourceLootBatch
    {
        private readonly List<LootItem> _items = new();

        public IReadOnlyList<LootItem> Items => _items;
        public bool IsClosed { get; private set; }

        public int Count => _items.Count;

        internal void Add(LootItem item)
        {
            if (!IsClosed && item != null)
            {
                _items.Add(item);
            }
        }

        internal void Close()
        {
            IsClosed = true;
        }
    }
}