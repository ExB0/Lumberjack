using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using GameManagers;
using Loot;

namespace Player
{
    public class Collector : MonoBehaviour
    {
        private readonly Queue<LootItem> _collectionQueue = new();
        private readonly HashSet<LootItem> _activeCollections = new();

        [Header("Collection")]
        [SerializeField] private LayerMask _layerMask = ~0;

        [SerializeField] private bool _automaticPickup = true;

        [SerializeField] private float _collectDelay = 0.05f;

        [SerializeField] private float _betweenItemsDelay = 0.1f;

        [Header("Animation")]
        [SerializeField] private float _jumpHeight = 2f;

        [SerializeField] private float _duration = 0.6f;

        private Coroutine _collectCoroutine;
        private BackpackStacks _backpackStacks;
        private WaitForSeconds _collectDelayWait;
        private WaitForSeconds _betweenItemsDelayWait;
        private bool _isCancelling;

        public event Action<LootType, int> ItemCollected;

        public BackpackStacks BackpackStacks => _backpackStacks;

        private void Awake()
        {
            _backpackStacks = GetComponent<BackpackStacks>();

            _collectDelayWait = new WaitForSeconds(
                Mathf.Max(0f, _collectDelay));

            _betweenItemsDelayWait = new WaitForSeconds(
                Mathf.Max(0f, _betweenItemsDelay));
        }

        private void OnDisable()
        {    CancelPendingCollections();
        }

        private void OnTriggerEnter(Collider other)
        {
            TryQueue(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryQueue(other);
        }

        public void SetAutomaticPickup(bool enabled)
        {
            _automaticPickup = enabled;
        }

        public void RequestCollection(LootItem item)
        {
            if (!isActiveAndEnabled ||
                item == null ||
                !item.IsAvailable ||
                _collectionQueue.Contains(item))
            {
                return;
            }

            _collectionQueue.Enqueue(item);

            if (_collectCoroutine == null)
            {
                _collectCoroutine = StartCoroutine(CollectRoutine());
            }
        }

        
        public bool TryCollect(
            LootItem item,
            Action<bool> onCompleted = null)
        {
            if (!isActiveAndEnabled ||
                _isCancelling ||
                _backpackStacks == null ||
                item == null)
            {
                onCompleted?.Invoke(false);
                return false;
            }

            LootType lootType = item.LootType;

            if (!_backpackStacks.CanFit(
                    lootType,
                    item.Amount) ||
                !item.TryClaim(this))
            {
                onCompleted?.Invoke(false);
                return false;
            }

            ResourceStack stack =
                _backpackStacks.GetOrCreateStack(lootType);

            Vector3 groundPosition = item.transform.position;

            Vector3 targetLocalPosition =
                stack.GetNextLocalPosition(item);

            stack.BeginCollection(item);
            _activeCollections.Add(item);

            item.StopLevitating();

            item.Move(
                this,
                stack.transform,
                targetLocalPosition,
                _jumpHeight,
                _duration,
                success => OnCollectionCompleted(
                    item,
                    stack,
                    lootType,
                    groundPosition,
                    success,
                    onCompleted));

            return true;
        }

        
        public void CancelPendingCollections()
        {
            if (_isCancelling)
            {
                return;
            }

            _isCancelling = true;

            try
            {
                if (_collectCoroutine != null)
                {
                    StopCoroutine(_collectCoroutine);
                    _collectCoroutine = null;
                }

                _collectionQueue.Clear();
                
                var items = new List<LootItem>(_activeCollections);

                foreach (LootItem item in items)
                {
                    if (item != null)
                    {
                        item.CancelMove(this);
                    }
                }
            }
            finally
            {
                _activeCollections.Clear();
                _isCancelling = false;
            }
        }

        
        private void TryQueue(Collider other)
        {
            if (!_automaticPickup || _isCancelling)
            {
                return;
            }

            bool isLayerAllowed =
                (_layerMask.value & (1 << other.gameObject.layer)) != 0;

            if (!isLayerAllowed)
            {
                return;
            }

            if (other.TryGetComponent(out LootItem item))
            {
                RequestCollection(item);
            }
        }

        private IEnumerator CollectRoutine()
        {
            yield return _collectDelayWait;

            while (_collectionQueue.Count > 0)
            {
                LootItem item = _collectionQueue.Dequeue();

                if (item == null || !item.IsAvailable)
                {
                    continue;
                }

                bool collectionStarted = TryCollect(item);

                if (collectionStarted)
                {

                    yield return _betweenItemsDelayWait;
                }
            }

            _collectCoroutine = null;
        }

        
        private void OnCollectionCompleted(
            LootItem item,
            ResourceStack stack,
            LootType lootType,
            Vector3 groundPosition,
            bool success,
            Action<bool> onCompleted)
        {
            _activeCollections.Remove(item);

            if (stack != null)
            {
                stack.EndCollection(item);
            }

            bool isStored =
                success &&
                !_isCancelling &&
                isActiveAndEnabled &&
                _backpackStacks != null &&
                stack != null &&
                item != null &&
                item.isActiveAndEnabled;

            if (item != null)
            {
                if (isStored)
                {
                    stack.Add(item);
                }
                else
                {
                    item.transform.SetParent(null, true);
                    item.transform.position = groundPosition;
                }

                item.ReleaseClaim(this);
            }

            if (stack != null)
            {
                stack.Reflow();
            }

            if (_backpackStacks != null)
            {
                _backpackStacks.NotifyResourceChanged(lootType);

                if (stack != null && stack.IsEmpty)
                {
                    _backpackStacks.RemoveStack(lootType);
                }
            }

            if (isStored && SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayCollectSound();
            }

            if (isStored && item != null)
            {
                ItemCollected?.Invoke(lootType, item.Amount);
            }

            onCompleted?.Invoke(isStored);
        }
    }
}