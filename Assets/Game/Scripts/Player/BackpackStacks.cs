using Loot;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Player
{
    public class BackpackStacks : MonoBehaviour
    {
        [Header("Stack Settings")]
        [SerializeField] private Transform _stacksRoot;

        private readonly Dictionary<LootType, ResourceStack> _stacks = new();

        public event Action<LootType, int> ResourceChanged;

        private void Awake()
        {
            if (_stacksRoot == null)
                _stacksRoot = transform;
        }

        public ResourceStack GetOrCreateStack(LootType lootType)
        {
            if (_stacks.TryGetValue(lootType, out ResourceStack stack))
                return stack;

            stack = CreateStack(lootType);

            _stacks.Add(lootType, stack);

            UpdateStackPositions();

            return stack;
        }

        public void NotifyResourceChanged(
            LootType lootType)
        {
            ResourceChanged?.Invoke(
                lootType,
                GetAmount(lootType));
        }

        public int GetAmount(LootType lootType)
        {
            if (TryGetStack(lootType, out ResourceStack stack) == false)
                return 0;

            return stack.Count;
        }

        public void RemoveStack(LootType lootType)
        {
            if (_stacks.TryGetValue(
                    lootType,
                    out ResourceStack stack) == false)
                return;

            _stacks.Remove(lootType);

            if (stack != null)
                Destroy(stack.gameObject);

            UpdateStackPositions();

            ResourceChanged?.Invoke(
                lootType,
                0);
        }

        public bool TryGetStack(LootType lootType, out ResourceStack stack)
        {
            return _stacks.TryGetValue(lootType, out stack);
        }

        public bool HasStack(LootType lootType)
        {
            return _stacks.ContainsKey(lootType);
        }

        public ResourceStack GetStack(LootType lootType)
        {
            _stacks.TryGetValue(lootType, out ResourceStack stack);

            return stack;
        }

        private ResourceStack CreateStack(LootType lootType)
        {
            GameObject stackObject = new($"{lootType} Stack");

            stackObject.transform.SetParent(_stacksRoot, false);

            ResourceStack stack = stackObject.AddComponent<ResourceStack>();

            stack.Initialize(lootType);

            return stack;
        }

        private void UpdateStackPositions()
        {
            float currentX = 0f;

            foreach (ResourceStack stack in _stacks.Values)
            {
                stack.transform.localPosition = new Vector3(0, 0f, currentX);

                currentX -= stack.Width;
            }
        }
    }
}