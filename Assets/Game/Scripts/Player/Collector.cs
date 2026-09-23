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
        private readonly Queue<LootItem> CollectionQueue = new();

        [Header("Collection")]
        [SerializeField] private LayerMask _layerMask = ~0;
        [SerializeField] private bool _automaticPickup = true;
        [SerializeField] private float _collectDelay = 0.05f;
        [SerializeField] private float _betweenItemsDelay = 0.1f;

        [Header("Backpack")]
        [SerializeField] private BackpackStacks _backpackStacks;

        [Header("Animation")]
        [SerializeField] private float _jumpHeight = 2f;
        [SerializeField] private float _duration = 0.6f;

        private Coroutine _collectCoroutine;
        private WaitForSeconds _collectDelayWait;
        private WaitForSeconds _betweenItemsDelayWait;
        //private bool _isCollecting;

        public BackpackStacks BackpackStacks => _backpackStacks;

        private void Awake()
        {
            if (_backpackStacks == null)
            {
                _backpackStacks = GetComponentInChildren<BackpackStacks>();
            }

            _collectDelayWait = new WaitForSeconds(
                Mathf.Max(0f, _collectDelay));

            _betweenItemsDelayWait = new WaitForSeconds(
                Mathf.Max(0f, _betweenItemsDelay));
        }

        private void OnDisable()
        {
            if (_collectCoroutine != null)
            {
                StopCoroutine(_collectCoroutine);
                _collectCoroutine = null;
            }

            CollectionQueue.Clear();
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
                CollectionQueue.Contains(item))
            {
                return;
            }

            CollectionQueue.Enqueue(item);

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
                //_isCollecting ||
                _backpackStacks == null ||
                item == null ||
                !item.TryClaim(this))
            {
                onCompleted?.Invoke(false);
                
                return false;
            }

            //_isCollecting = true;

            ResourceStack stack =
                _backpackStacks.GetOrCreateStack(item.LootType);

            Vector3 groundPosition = item.transform.position;
            Vector3 targetLocalPosition =
                stack.GetNextLocalPosition(item);

            stack.BeginCollection(item);

            item.Move(
                this,
                stack.transform,
                targetLocalPosition,
                _jumpHeight,
                _duration,
                success =>
                {
                    OnCollectionCompleted(
                        item,
                        stack,
                        groundPosition,
                        success,
                        onCompleted);
                });

            return true;
        }

        private void TryQueue(Collider other)
        {
            if (!_automaticPickup)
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
                item.StopLevitating();
                RequestCollection(item);
            }
        }

        private IEnumerator CollectRoutine()
        {
            yield return _collectDelayWait;

            while (CollectionQueue.Count > 0)
            {
                LootItem item = CollectionQueue.Dequeue();

                if (item == null || !item.IsAvailable)
                {
                    continue;
                }

                bool collectionStarted = TryCollect(item);

                if (collectionStarted)
                {
                    //while (_isCollecting)
                    //{
                    //    yield return null;
                    //}

                    yield return _betweenItemsDelayWait;
                }
            }

            _collectCoroutine = null;
        }

        private void OnCollectionCompleted(
            LootItem item,
            ResourceStack stack,
            Vector3 groundPosition,
            bool success,
            Action<bool> onCompleted)
        {
            if (item == null)
            {
                if (stack != null)
                {
                    stack.EndCollection(item);
                    stack.Reflow();
                }

                //_isCollecting = false;
                onCompleted?.Invoke(false);
                return;
            }

            bool isStored =
                success &&
                isActiveAndEnabled &&
                stack != null;

            if (isStored)
            {
                //Vector3 finalLocalPosition =
                //    stack.GetNextLocalPosition(item);

                //stack.Add(item, finalLocalPosition);
                stack.Add(item);

                _backpackStacks.NotifyResourceChanged(item.LootType);

                if (SoundManager.Instance != null)
                {
                    SoundManager.Instance.PlayCollectSound();
                }
            }
            else
            {
                item.transform.SetParent(null, true);
                item.transform.position = groundPosition;
            }

            item.ReleaseClaim(this);

            if (stack != null)
            {
                stack.EndCollection(item);
                stack.Reflow();
            }

            //_isCollecting = false;

            onCompleted?.Invoke(isStored);
        }
    }
}