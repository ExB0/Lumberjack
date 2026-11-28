using System;
using System.Collections.Generic;

using UnityEngine;

using Loot;

namespace Player
{
    public class BackpackStacks : MonoBehaviour
    {
        private readonly Dictionary<LootType, ResourceStack> Stacks = new();
        
        [SerializeField, Min(1)] private int _capacity = 2;
        [SerializeField, Min(1)] private int _maxResourceTypes = 2;

        private Transform _stacksRoot;

        public event Action<LootType, int> ResourceChanged;

        public Transform StacksRoot => _stacksRoot;
        
        private int _runtimeCapacity;
        
        public int Capacity =>
            _runtimeCapacity > 0
                ? _runtimeCapacity
                : Mathf.Max(1, _capacity);
        
        public int MaxResourceTypes =>
            Mathf.Max(1, _maxResourceTypes);

        public int ResourceTypeCount
        {
            get
            {
                int count = 0;

                foreach (ResourceStack stack in Stacks.Values)
                {
                    if (stack != null && !stack.IsEmpty)
                        count++;
                }

                return count;
            }
        }
        
        public int FreeCapacity
        {
            get
            {
                int remaining = Capacity;

                foreach (ResourceStack stack in Stacks.Values)
                {
                    if (stack == null)
                    {
                        continue;
                    }

                    remaining = Mathf.Max(
                        0,
                        remaining - stack.OccupiedAmount);
                }

                return remaining;
            }
        }

        private void Awake()
        {
            _stacksRoot = transform;
        }
        
        public bool CanFit(int amount)
        {
            return amount > 0 && amount <= FreeCapacity;
        }

        public bool CanFit(
            LootType lootType,
            int amount)
        {
            if (!CanFit(amount))
            {
                return false;
            }

            if (Stacks.TryGetValue(
                    lootType,
                    out ResourceStack existingStack) &&
                existingStack != null &&
                !existingStack.IsEmpty)
            {
                return true;
            }

            return ResourceTypeCount < MaxResourceTypes;
        }
        

        public void SetCapacity(int capacity)
        {
            _runtimeCapacity = Mathf.Max(1, capacity);
        }

        public ResourceStack GetOrCreateStack(LootType lootType)
        {
            if (Stacks.TryGetValue(lootType, out ResourceStack stack))
            {
                return stack;
            }

            stack = CreateStack(lootType);

            Stacks.Add(lootType, stack);

            UpdateStackPositions();

            return stack;
        }

        public void NotifyResourceChanged(LootType lootType)
        {
            ResourceChanged?.Invoke(
                lootType,
                GetAmount(lootType));
        }

        public int GetAmount(LootType lootType)
        {
            if (!TryGetStack(lootType, out ResourceStack stack))
            {
                return 0;
            }

            return stack.Amount;
        }

        public void RemoveStack(LootType lootType)
        {
            if (!Stacks.TryGetValue(lootType, out ResourceStack stack))
            {
                return;
            }

            if (stack != null && !stack.IsEmpty)
            {
                return;
            }

            Stacks.Remove(lootType);

            if (stack != null)
            {
                Destroy(stack.gameObject);
            }

            UpdateStackPositions();

            ResourceChanged?.Invoke(lootType, 0);
        }

        public bool TryGetStack(
            LootType lootType,
            out ResourceStack stack)
        {
            return Stacks.TryGetValue(lootType, out stack);
        }

        public void RemoveAmount(LootType lootType, int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            if (!Stacks.TryGetValue(lootType, out ResourceStack stack) || stack == null)
            {
                return;
            }

            // ВАЖНО: Если свойство Amount в ResourceStack имеет private set, 
            // вам всё равно придется изменить его в ResourceStack на internal set 
            // или добавить туда метод RemoveAmount. Иначе это не скомпилируется.
            //stack.Amount -= amount;

            // Если стек опустел, удаляем его
            if (stack.IsEmpty || stack.Amount <= 0)
            {
                RemoveStack(lootType);
            }
            else
            {
                // Если ресурс еще остался, просто обновляем UI
                NotifyResourceChanged(lootType);
            }
        }

        private ResourceStack CreateStack(LootType lootType)
        {
            GameObject stackObject =
                new GameObject($"{lootType} Stack");

            stackObject.transform.SetParent(
                _stacksRoot,
                false);

            ResourceStack stack =
                stackObject.AddComponent<ResourceStack>();

            stack.Initialize(lootType);

            return stack;
        }

        private void UpdateStackPositions()
        {
            float currentPosition = 0f;

            foreach (ResourceStack stack in Stacks.Values)
            {
                stack.transform.localPosition =
                    new Vector3(0f, 0f, currentPosition);

                currentPosition -= stack.Width;
            }
        }
    }
}