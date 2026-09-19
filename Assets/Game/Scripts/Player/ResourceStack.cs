using System.Collections.Generic;
using Loot;
using UnityEngine;
namespace Player
{
    public class ResourceStack : MonoBehaviour
    {
        [SerializeField]
        private float _itemSpacing = 0.02f;
        [SerializeField]
        private float _width = 0.5f;
        [SerializeField]
        private int _maxVisibleItems = 10;
        private readonly List<LootItem> _items = new();
        public float Width => _width;
        public int Count
        {
            get {
                Clean();
                return _items.Count;
            }
        }
        private int _incoming;
        public void BeginCollection() => _incoming++;
        public void EndCollection() => _incoming = Mathf.Max(0, _incoming - 1);
        public bool IsEmpty => Count == 0 && _incoming == 0;
        public int Amount
        {
            get {
                Clean();
                int total = 0;
                foreach (LootItem item in _items)
                    total += item.Amount;
                return total;
            }
        }
        public void Initialize(LootType type) => name = $"{type} Stack";
        private void Clean()
        {
            for (int i = _items.Count - 1; i >= 0; i--)
                if (_items[i] == null)
                    _items.RemoveAt(i);
        }
        public Vector3 GetNextLocalPosition(LootItem item)
        {
            Clean();
            float height = 0f;
            int visible = Mathf.Max(1, _maxVisibleItems);
            for (int i = 0; i < Mathf.Min(_items.Count, visible - 1); i++)
                height += _items[i].Height + _itemSpacing;
            return new Vector3(0f, height + item.Height * 0.5f, 0f);
        }
        public void Add(LootItem item, Vector3 localPosition)
        {
            if (item == null || _items.Contains(item))
                return;
            _items.Add(item);
            item.SetStack(this);
            item.transform.SetParent(transform, true);
            item.transform.localPosition = localPosition;
        }
        public LootItem PeekAvailable()
        {
            Clean();
            for (int i = _items.Count - 1; i >= 0; i--)
                if (_items[i].CanTransfer)
                    return _items[i];
            return null;
        }
        public bool Remove(LootItem item)
        {
            if (!_items.Remove(item))
                return false;
            if (item != null)
                item.SetStack(null);
            Reflow();
            return true;
        }
        public LootItem Remove()
        {
            LootItem item = PeekAvailable();
            if (item != null)
                Remove(item);
            return item;
        }
        public void Reflow()
        {
            Clean();
            float height = 0f;
            float lastY = 0f;
            for (int i = 0; i < _items.Count; i++)
            {
                LootItem item = _items[i];
                if (i < Mathf.Max(1, _maxVisibleItems))
                {
                    lastY = height + item.Height * 0.5f;
                    height += item.Height + _itemSpacing;
                }
                if (item.IsCollecting)
                    continue;
                item.transform.SetParent(transform, true);
                item.transform.localPosition = new Vector3(0f, lastY, 0f);
            }
        }
    }
}
