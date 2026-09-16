using System.Collections;
using System.Collections.Generic;
using GameManagers;
using Loot;
using UnityEngine;

namespace Player
{
    public class Collector : MonoBehaviour
    {
        [SerializeField] private LayerMask _layerMask;

        [Header("Backpack")]
        [SerializeField] private BackpackStacks _backpackStacks;

        [Header("Animation")]
        [SerializeField] private float _collectDelay = 0.05f;
        [SerializeField] private float _betweenItemsDelay = 0.1f;
        [SerializeField] private float _jumpHeight = 2f;
        [SerializeField] private float _duration = 0.6f;

        private readonly Queue<LootItem> _collectionQueue = new();

        private Coroutine _collectCoroutine;

        public BackpackStacks BackpackStacks => _backpackStacks;

        private void Awake()
        {
            if (_backpackStacks == null)
                _backpackStacks = GetComponentInChildren<BackpackStacks>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out LootItem lootItem) == false)
                return;

            if (lootItem.IsCollecting)
                return;

            if (_collectionQueue.Contains(lootItem))
                return;

            _collectionQueue.Enqueue(lootItem);

            _collectCoroutine ??= StartCoroutine(CollectRoutine());
        }

        private IEnumerator CollectRoutine()
        {
            yield return new WaitForSeconds(_collectDelay);

            while (_collectionQueue.Count > 0)
            {
                LootItem lootItem = _collectionQueue.Dequeue();

                if (lootItem == null)
                    continue;

                ResourceStack stack = _backpackStacks.GetOrCreateStack(lootItem.LootType);

                Vector3 targetLocalPosition = stack.GetNextLocalPosition(lootItem);

                if (SoundManager.Instance != null)
                    SoundManager.Instance.PlayCollectSound();

                lootItem.CollectWithAnimation(stack.transform, targetLocalPosition, _jumpHeight, _duration, () => 
                AddLoot(stack, lootItem, targetLocalPosition));

                yield return new WaitForSeconds(_betweenItemsDelay);
            }

            _collectCoroutine = null;
        }

        private void AddLoot(ResourceStack stack, LootItem lootItem, Vector3 targetLocalPosition)
        {
            stack.Add(lootItem, targetLocalPosition);
            _backpackStacks.NotifyResourceChanged(lootItem.LootType);
        }
    }
}