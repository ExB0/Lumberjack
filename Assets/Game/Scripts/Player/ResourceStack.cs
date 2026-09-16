using System.Collections.Generic;
using Loot;
using UnityEngine;

namespace Player
{
    public class ResourceStack : MonoBehaviour
    {
        [Header("Stack Settings")]
        [SerializeField] private float _itemSpacing = 0.02f;
        [SerializeField] private float _width = 0.5f;
        [SerializeField] private int _maxVisibleItems = 10;

        private readonly Stack<LootItem> _items = new();
        private Vector3 _maxVisiblePosition;
        private int _reservedItemsCount;
        private float _stackHeight;

        public float Width => _width;

        public bool IsEmpty => _items.Count == 0;

        public int Count => _items.Count;

        public void Initialize(LootType lootType)
        {
            name = $"{lootType} Stack";
        }

        public Vector3 GetNextLocalPosition(LootItem item)
        {
            if (_reservedItemsCount >= _maxVisibleItems)
                return _maxVisiblePosition;

            float yPosition = _stackHeight + item.Height / 2f;

            Vector3 position = new(0f, yPosition, 0f);

            _stackHeight += item.Height + _itemSpacing;

            _reservedItemsCount++;

            if (_reservedItemsCount == _maxVisibleItems)
                _maxVisiblePosition = position;

            return position;
        }

        public void Add(LootItem item, Vector3 localPosition)
        {
            if (item == null)
                return;

            _items.Push(item);

            item.transform.SetParent(transform, false);

            item.transform.localPosition = localPosition;
        }

        public LootItem Remove()
        {
            if (_items.Count == 0)
                return null;

            LootItem item = _items.Pop();

            _stackHeight -= item.Height + _itemSpacing;
            _stackHeight = Mathf.Max(0f, _stackHeight);

            _reservedItemsCount = Mathf.Max(0, _reservedItemsCount - 1);

            if (_reservedItemsCount < _maxVisibleItems)
            {
                _maxVisiblePosition = Vector3.zero;
            }

            return item;
        }
    }
}