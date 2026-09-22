using System.Collections.Generic;

using UnityEngine;

using Loot;

namespace Player
{
    public class ResourceStack : MonoBehaviour
    {
        private readonly List<LootItem> Items = new();

        [SerializeField] private float _itemSpacing = 0.02f;
        [SerializeField] private float _width = 0.5f;
        [SerializeField] private int _maxVisibleItems = 10;

        private int _incoming;

        public float Width => _width;

        public int Count
        {
            get
            {
                RemoveMissingItems();

                return Items.Count;
            }
        }

        public bool IsEmpty => Count == 0 && _incoming == 0;

        public int Amount
        {
            get
            {
                RemoveMissingItems();

                int totalAmount = 0;

                foreach (LootItem item in Items)
                {
                    totalAmount += item.Amount;
                }

                return totalAmount;
            }
        }

        public void Initialize(LootType type)
        {
            name = $"{type} Stack";
        }

        public void BeginCollection()
        {
            _incoming++;
        }

        public void EndCollection()
        {
            _incoming = Mathf.Max(0, _incoming - 1);
        }

        public Vector3 GetNextLocalPosition(LootItem item)
        {
            RemoveMissingItems();

            float height = 0f;
            int visibleItemsCount = Mathf.Max(1, _maxVisibleItems);

            for (int i = 0; i < Mathf.Min(Items.Count, visibleItemsCount - 1); i++)
            {
                height += Items[i].Height + _itemSpacing;
            }

            return new Vector3(
                0f,
                height + item.Height * 0.5f,
                0f);
        }

        public void Add(LootItem item, Vector3 localPosition)
        {
            if (item == null || Items.Contains(item))
            {
                return;
            }

            Items.Add(item);

            item.SetStack(this);

            item.transform.SetParent(transform, true);
            item.transform.localPosition = localPosition;
        }

        public LootItem PeekAvailable()
        {
            RemoveMissingItems();

            for (int i = Items.Count - 1; i >= 0; i--)
            {
                if (Items[i].CanTransfer)
                {
                    return Items[i];
                }
            }

            return null;
        }

        public bool Remove(LootItem item)
        {
            if (!Items.Remove(item))
            {
                return false;
            }

            if (item != null)
            {
                item.SetStack(null);
            }

            Reflow();

            return true;
        }

        public LootItem Remove()
        {
            LootItem item = PeekAvailable();

            if (item != null)
            {
                Remove(item);
            }

            return item;
        }

        public void Reflow()
        {
            RemoveMissingItems();

            float height = 0f;
            float lastPositionY = 0f;
            int visibleItemsCount = Mathf.Max(1, _maxVisibleItems);

            for (int i = 0; i < Items.Count; i++)
            {
                LootItem item = Items[i];

                if (i < visibleItemsCount)
                {
                    lastPositionY =
                        height + item.Height * 0.5f;

                    height +=
                        item.Height + _itemSpacing;
                }

                if (item.IsCollecting)
                {
                    continue;
                }

                item.transform.SetParent(transform, true);

                item.transform.localPosition =
                    new Vector3(0f, lastPositionY, 0f);
            }
        }

        private void RemoveMissingItems()
        {
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                if (Items[i] == null)
                {
                    Items.RemoveAt(i);
                }
            }
        }
    }
}