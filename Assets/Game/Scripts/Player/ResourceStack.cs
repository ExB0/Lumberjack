using System.Collections.Generic;
using UnityEngine;
using Loot;

namespace Player
{
    public class ResourceStack : MonoBehaviour
    {
        private readonly List<LootItem> _items = new();
        private readonly List<LootItem> _incomingItems = new();

        [SerializeField] private float _itemSpacing = 0.02f;
        [SerializeField] private float _width = 0.5f;
        [SerializeField] private int _maxVisibleItems = 10;

        public float Width => _width;

        public int Count
        {
            get
            {
                RemoveMissingItems();
                return _items.Count;
            }
        }

        public bool IsEmpty => Count == 0 && _incomingItems.Count == 0;

        public int Amount
        {
            get
            {
                RemoveMissingItems();

                int totalAmount = 0;

                foreach (LootItem item in _items)
                {
                    totalAmount += item.Amount;
                }

                return totalAmount;
            }
        }
        
        public int OccupiedAmount
        {
            get
            {
                RemoveMissingItems();
        
                long amount = 0;
        
                foreach (LootItem item in _items)
                {
                    amount += item.Amount;
                }

                foreach (LootItem item in _incomingItems)
                {
                    if (!_items.Contains(item))
                    {
                        amount += item.Amount;
                    }
                }
        
                return (int)System.Math.Min(amount, int.MaxValue);
            }
        }

        /// <summary>
        /// Сколько из этого стека можно потратить прямо сейчас. Предметы,
        /// которые уже забрал сборщик, не считаются.
        /// </summary>
        public int AvailableAmount
        {
            get
            {
                RemoveMissingItems();

                int totalAmount = 0;

                foreach (LootItem item in _items)
                {
                    if (item != null && item.CanTransfer)
                    {
                        totalAmount += item.Amount;
                    }
                }

                return totalAmount;
            }
        }

        public void Initialize(LootType type)
        {
            name = $"{type} Stack";
        }

        public void BeginCollection(LootItem item)
        {
            if (item != null && !_incomingItems.Contains(item))
            {
                _incomingItems.Add(item);
            }
        }

        public void EndCollection(LootItem item)
        {
            if (item != null)
            {
                _incomingItems.Remove(item);
                RemoveMissingItems();
            }
        }

        public Vector3 GetNextLocalPosition(LootItem item)
        {
            RemoveMissingItems();

            float height = 0f;
            int visibleItemsCount = Mathf.Max(1, _maxVisibleItems);

            int addedCount = Mathf.Min(_items.Count, visibleItemsCount - 1);

            for (int i = 0; i < addedCount; i++)
            {
                height += _items[i].Height + _itemSpacing;
            }

            int incomingToCount = Mathf.Min(
                _incomingItems.Count,
                Mathf.Max(0, visibleItemsCount - 1 - addedCount));

            for (int i = 0; i < incomingToCount; i++)
            {
                LootItem incoming = _incomingItems[i];

                if (incoming != null && incoming != item)
                {
                    height += incoming.Height + _itemSpacing;
                }
            }

            return new Vector3(0f, height + item.Height * 0.5f, 0f);
        }

        public void Add(LootItem item)
        {
            if (item == null || _items.Contains(item))
            {
                return;
            }

            _items.Add(item);

            item.SetStack(this);

            item.transform.SetParent(transform, true);
            item.transform.localPosition = GetNextLocalPosition(item);
            item.transform.localRotation = Quaternion.identity;
        }

        public LootItem PeekAvailable()
        {
            RemoveMissingItems();

            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (_items[i].CanTransfer)
                {
                    return _items[i];
                }
            }

            return null;
        }

        public bool Remove(LootItem item)
        {
            if (!_items.Remove(item))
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

            for (int i = 0; i < _items.Count; i++)
            {
                LootItem item = _items[i];

                if (i < visibleItemsCount)
                {
                    lastPositionY = height + item.Height * 0.5f;

                    height += item.Height + _itemSpacing;
                }

                if (item.IsCollecting)
                {
                    continue;
                }

                item.transform.SetParent(transform, true);
                item.transform.localPosition = new Vector3(0f, lastPositionY, 0f);
                item.transform.localRotation = Quaternion.identity;
            }
        }

        private void RemoveMissingItems()
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (_items[i] == null)
                {
                    _items.RemoveAt(i);
                }
            }

            for (int i = _incomingItems.Count - 1; i >= 0; i--)
            {
                if (_incomingItems[i] == null)
                {
                    _incomingItems.RemoveAt(i);
                }
            }
        }
    }
}
