using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Player;
using UnityEngine;

namespace Loot
{
    [RequireComponent(typeof(Collider), typeof(CollectionAnimator))]
    public class LootItem : MonoBehaviour
    {
        [SerializeField]
        private LootType _lootType;
        [SerializeField, Min(1)]
        private int _amount = 1;
        private Collider _collider;
        private CollectionAnimator _animation;
        private object _owner;
        private ResourceStack _stack;
        private bool _moving;
        private Rigidbody _body;
        private bool _worldKinematic;
        public LootType LootType => _lootType;
        public int Amount => _amount;
        public float Height { get; private set; }
        public bool IsCollecting => _owner != null || _moving;
        public bool IsAvailable =>
            isActiveAndEnabled && _amount > 0 && _stack == null && _owner == null && !_moving;
        public bool CanTransfer =>
            isActiveAndEnabled && _amount > 0 && _stack != null && _owner == null && !_moving;
        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _body = GetComponent<Rigidbody>();
            if (_body != null)
                _worldKinematic = _body.isKinematic;
            _animation = GetComponent<CollectionAnimator>();
            Height = Mathf.Max(0.02f, _collider.bounds.size.y);
        }
        private void OnDisable()
        {
            _animation?.Cancel();
        }
        public void Init(LootType type, int amount)
        {
            _lootType = type;
            _amount = Mathf.Max(1, amount);
        }
        public bool TryClaim(object owner, bool fromStack = false)
        {
            if (owner == null || (fromStack ? !CanTransfer : !IsAvailable))
                return false;
            _owner = owner;
            if (_body != null)
                _body.isKinematic = true;
            _collider.enabled = false;
            return true;
        }
        public void ReleaseClaim(object owner)
        {
            if (!ReferenceEquals(_owner, owner))
                return;
            _owner = null;
            if (_stack == null && _amount > 0 && _body != null)
                _body.isKinematic = _worldKinematic;
            if (_collider != null)
                _collider.enabled = _stack == null && _amount > 0;
        }
        public void SetStack(ResourceStack stack)
        {
            _stack = stack;
            if (_collider != null)
                _collider.enabled = stack == null && _owner == null && _amount > 0;
        }
        public void Consume(int amount) => _amount = Mathf.Max(0, _amount - Mathf.Max(0, amount));
        public async UniTask<bool> MoveAsync(object owner, Transform target, Vector3 localPosition,
                                             float height, float duration, CancellationToken token)
        {
            if (!ReferenceEquals(_owner, owner) || _moving)
                return false;
            _moving = true;
            try
            {
                return await _animation.MoveAsync(target, localPosition, height, duration, token);
            }
            finally
            {
                _moving = false;
            }
        }
        public void Collect(Collector collector)
        {
            if (collector != null)
                collector.RequestCollection(this);
        }
        public void CollectWithAnimation(Transform parent, Vector3 position, float height,
                                         float duration, Action onComplete = null)
        {
            LegacyAsync(parent, position, height, duration, onComplete).Forget();
        }
        private async UniTask LegacyAsync(Transform parent, Vector3 position, float height,
                                          float duration, Action callback)
        {
            object owner = new object();
            if (!TryClaim(owner, _stack != null))
                return;
            try
            {
                if (await MoveAsync(owner, parent, position, height, duration,
                                    this.GetCancellationTokenOnDestroy()))
                    callback?.Invoke();
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (this != null)
                    ReleaseClaim(owner);
            }
        }
    }
}
