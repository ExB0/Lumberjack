using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameManagers;
using Loot;
using UnityEngine;
namespace Player
{
    public class Collector : MonoBehaviour
    {
        [SerializeField]  private LayerMask _layerMask = ~0;
        [SerializeField]  private bool _automaticPickup = true; 
        [SerializeField]  private BackpackStacks _backpackStacks;
        [SerializeField]  private float _collectDelay = 0.05f;
        [SerializeField]  private float _betweenItemsDelay = 0.1f;
        [SerializeField]  private float _jumpHeight = 2f;
        [SerializeField]  private float _duration = 0.1f;
        
        private readonly Queue<LootItem> _queue = new();
        
        private CancellationTokenSource _life;
        private bool _processing;
        private bool _collecting;
        
        public BackpackStacks BackpackStacks => _backpackStacks;
        
        public void SetAutomaticPickup(bool enabled) => _automaticPickup = enabled;
        
        private void Awake()
        {
            if (_backpackStacks == null)
                _backpackStacks = GetComponentInChildren<BackpackStacks>();
        }
        private void OnEnable()
        {
            _life = new CancellationTokenSource();
        }
        private void OnDisable()
        {
            _life?.Cancel();
            _life?.Dispose();
            _life = null;
            _queue.Clear();
        }
        
        private void OnTriggerEnter(Collider other) => TryQueue(other);
        private void OnTriggerStay(Collider other) => TryQueue(other);
        
        private void TryQueue(Collider other)
        {
            if (!_automaticPickup || ((_layerMask.value & (1 << other.gameObject.layer)) == 0))
                return;
            if (other.TryGetComponent(out LootItem item))
                RequestCollection(item);
        }
        public void RequestCollection(LootItem item)
        {
            if (!isActiveAndEnabled || item == null || !item.IsAvailable)
                return;
            if (!_queue.Contains(item))
                _queue.Enqueue(item);
            if (!_processing && _life != null)
                ProcessAsync(_life.Token).Forget();
        }
        private async UniTask ProcessAsync(CancellationToken token)
        {
            _processing = true;
            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0f, _collectDelay)),
                                    cancellationToken: token);
                while (_queue.Count > 0)
                {
                    token.ThrowIfCancellationRequested();
                    await TryCollectAsync(_queue.Dequeue(), token);
                    await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0.01f, _betweenItemsDelay)),
                                        cancellationToken: token);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
            finally
            {
                _processing = false;
            }
        }
        public async UniTask<bool> TryCollectAsync(LootItem item, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (_collecting || _life == null || _backpackStacks == null || item == null ||
                !item.TryClaim(this))
                return false;
            _collecting = true;
            bool stored = false;
            ResourceStack stack = null;
            Vector3 groundPosition = item.transform.position;
            using CancellationTokenSource linked =
                CancellationTokenSource.CreateLinkedTokenSource(token, _life.Token);
            try
            {
                stack = _backpackStacks.GetOrCreateStack(item.LootType);
                stack.BeginCollection();
                Vector3 position = stack.GetNextLocalPosition(item);
                if (!await item.MoveAsync(this, stack.transform, position, _jumpHeight, _duration,
                                          linked.Token))
                    return false;
                linked.Token.ThrowIfCancellationRequested();
                if (item == null || stack == null)
                    return false;
                stack.Add(item, stack.GetNextLocalPosition(item));
                stored = true;
                _backpackStacks.NotifyResourceChanged(item.LootType);
                if (SoundManager.Instance != null)
                    SoundManager.Instance.PlayCollectSound();
                return true;
            }
            finally
            {
                if (item != null)
                {
                    if (!stored)
                    {
                        item.transform.SetParent(null, true);
                        item.transform.position = groundPosition;
                    }
                    item.ReleaseClaim(this);
                }
                if (stack != null)
                {
                    stack.EndCollection();
                    stack.Reflow();
                }
                _collecting = false;
            }
        }
    }
}
