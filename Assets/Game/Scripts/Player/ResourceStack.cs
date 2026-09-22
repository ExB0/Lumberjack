using System.Collections.Generic;
using UnityEngine;
using Loot;

namespace Player
{
    public class ResourceStack : MonoBehaviour
    {
        private const float Half = 0.5f;

        [SerializeField] private float _width = 0.5f;
        [SerializeField] private float _itemSpacing = 0.02f;
        [SerializeField] private int _maxVisibleItems = 10;

        private readonly List<LootItem> _items = new();
        private int _incoming;

        public float Width => _width;

        public bool IsEmpty =>
            Count == 0 && _incoming == 0;

        public int Count
        {
            get 
            { 
                Clean(); 
                return _items.Count; 
            }
        }

        public int Amount
        {
            get
            {
                Clean();

                int total = 0;

                foreach (LootItem item in _items)
                    total += item.Amount;

                return total;
            }
        }

        public void BeginCollection() => _incoming++;

        public void EndCollection() => _incoming = Mathf.Max(0, _incoming - 1);

        public void Initialize(LootType type) =>
            name = $"{type} Stack";

        public Vector3 GetNextLocalPosition(LootItem item)
        {
            Clean();

            int slot = Mathf.Min(_items.Count, GetVisibleCount() - 1);
            float bottomY = GetStackedHeight(slot);

            return new Vector3(0f, bottomY + GetHalfHeight(item), 0f);
        }

        public void Add(LootItem item, Vector3 localPosition)
        {
            if (item == null || _items.Contains(item))
                return;

            _items.Add(item);

            item.SetStack(this);

            ApplyPosition(item, localPosition.y);
        }

        public LootItem PeekAvailable()
        {
            Clean();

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
            if (_items.Remove(item) == false)
                return false;

            if (item != null)
                item.SetStack(null);

            Reflow();
            return true;
        }

        public void Reflow()
        {
            Clean();

            int visible = GetVisibleCount();

            for (int i = 0; i < _items.Count; i++)
            {
                LootItem item = _items[i];

                if (item.IsCollecting)
                    continue;

                int slot = Mathf.Min(i, visible - 1);

                ApplyPosition(item, GetSlotCenterY(slot));
            }
        }

        private float GetSlotCenterY(int index) =>
            GetStackedHeight(index) + GetHalfHeight(_items[index]);

        private float GetStackedHeight(int count)
        {
            float height = 0f;

            for (int i = 0; i < count; i++)
                height += _items[i].Height + _itemSpacing;

            return height;
        }

        private static float GetHalfHeight(LootItem item) =>
            item.Height * Half;

        private int GetVisibleCount() =>
            Mathf.Max(1, _maxVisibleItems);

        private void ApplyPosition(LootItem item, float y)
        {
            item.transform.SetParent(transform, true);
            item.transform.localPosition = new Vector3(0f, y, 0f);
        }

        private void Clean()
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (_items[i] == null)
                {
                    _items.RemoveAt(i);
                }
            }
        }
    }
}