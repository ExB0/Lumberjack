using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Loot;
using Player;

namespace UnloadingArea
{
    public abstract class LootInteractor : MonoBehaviour
    {
        [Header("Animation")]
        [SerializeField] protected float _jumpHeight = 2f;
        [SerializeField] protected float _duration = 0.3f;
        [SerializeField] protected float _betweenItemsDelay = 0.1f;

        protected UnloadingAreaImpacter _unloadingAreaImpacter;
        protected Coroutine _coroutine;

        protected abstract IReadOnlyList<ILootRequirement> Requirements { get; }

        protected bool HasItemsInBackpack(LootType lootType)
        {
            var backpack = _unloadingAreaImpacter != null ? _unloadingAreaImpacter.BackpackStacks : null;

            return backpack != null
                   && backpack.TryGetStack(lootType, out ResourceStack stack)
                   && stack.Count > 0;
        }

        protected LootItem GetItemFromStack(LootType lootType)
        {
            BackpackStacks backpack = _unloadingAreaImpacter.BackpackStacks;

            if (backpack == null)
                return null;

            if (!backpack.TryGetStack(lootType, out ResourceStack stack))
                return null;

            LootItem item = stack.Remove();

            if (item == null)
                return null;

            item.transform.SetParent(null);

            backpack.NotifyResourceChanged(lootType);

            if (stack.IsEmpty)
                backpack.RemoveStack(lootType);

            return item;
        }

        protected bool AnyItemsInFlight()
        {
            foreach (var requirement in Requirements)
            {
                if (requirement.PendingAmount > 0)
                    return true;
            }

            return false;
        }

        protected IEnumerator WaitForItemsInFlight(float timeout = 5f)
        {
            while (AnyItemsInFlight() && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }

            if (timeout <= 0f)
                Debug.LogWarning($"[{GetType().Name}] Timeout waiting for items in flight!");
        }

        protected void StartItemAnimation(LootItem item, ILootRequirement requirement)
        {
            requirement.AddPending(item.Amount);

            item.CollectWithAnimation(
                transform,
                Vector3.zero,
                _jumpHeight,
                _duration,
                () => OnItemAnimationComplete(item, requirement));
        }

        protected abstract void OnItemAnimationComplete(LootItem item, ILootRequirement requirement);

        protected void StopInteractionCoroutine()
        {
            if (_coroutine != null)
            {
                StopCoroutine(_coroutine);
                _coroutine = null;
            }
        }

        protected virtual void OnDisable()
        {
            StopInteractionCoroutine();
        }
    }
}