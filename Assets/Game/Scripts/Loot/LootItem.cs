using System;

using UnityEngine;

using Player;

using UI;

namespace Loot
{
    [RequireComponent(typeof(Collider), typeof(CollectionAnimator))]
    public class LootItem : MonoBehaviour
    {
        private const float MinimumHeight = 0.02f;

        [SerializeField] private LootType _lootType;
        [SerializeField, Min(1)] private int _amount = 1;

        private Collider _collider;
        private CollectionAnimator _collectionAnimator;
        private object _owner;
        private ResourceStack _stack;
        private Rigidbody _rigidbody;
        private bool _isMoving;
        private bool _initialKinematicState;

        public LootType LootType => _lootType;
        public int Amount => _amount;
        public float Height { get; private set; }
        public bool IsCollecting => _owner != null || _isMoving;

        public bool IsAvailable =>
            isActiveAndEnabled &&
            _amount > 0 &&
            _stack == null &&
            _owner == null &&
            !_isMoving;

        public bool CanTransfer =>
            isActiveAndEnabled &&
            _amount > 0 &&
            _stack != null &&
            _owner == null &&
            !_isMoving;

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _collectionAnimator = GetComponent<CollectionAnimator>();
            _rigidbody = GetComponent<Rigidbody>();

            if (_rigidbody != null)
            {
                _initialKinematicState = _rigidbody.isKinematic;
            }

            Height = Mathf.Max(
                MinimumHeight,
                _collider.bounds.size.y);
        }

        private void OnDisable()
        {
            _collectionAnimator?.Cancel();
            _isMoving = false;
        }

        public void Initialize(LootType type, int amount)
        {
            _lootType = type;
            _amount = Mathf.Max(1, amount);
        }

        public bool TryClaim(object owner, bool fromStack = false)
        {
            if (owner == null)
            {
                return false;
            }

            bool canClaim = fromStack
                ? CanTransfer
                : IsAvailable;

            if (!canClaim)
            {
                return false;
            }

            _owner = owner;

            if (_rigidbody != null)
            {
                _rigidbody.isKinematic = true;
            }

            if (_collider != null)
            {
                _collider.enabled = false;
            }

            return true;
        }

        public void ReleaseClaim(object owner)
        {
            if (!ReferenceEquals(_owner, owner))
            {
                return;
            }

            _owner = null;

            if (_stack == null &&
                _amount > 0 &&
                _rigidbody != null)
            {
                _rigidbody.isKinematic = _initialKinematicState;
            }

            if (_collider != null)
            {
                _collider.enabled =
                    _stack == null &&
                    _amount > 0;
            }
        }

        public void SetStack(ResourceStack stack)
        {
            _stack = stack;

            if (_collider != null)
            {
                _collider.enabled =
                    stack == null &&
                    _owner == null &&
                    _amount > 0;
            }
        }

        public void Consume(int amount)
        {
            int consumedAmount = Mathf.Max(0, amount);

            _amount = Mathf.Max(
                0,
                _amount - consumedAmount);
        }

        public void Move(
            object owner,
            Transform target,
            Vector3 localPosition,
            float height,
            float duration,
            Action<bool> onCompleted = null)
        {
            if (!ReferenceEquals(_owner, owner) ||
                _isMoving ||
                _collectionAnimator == null)
            {
                onCompleted?.Invoke(false);
                return;
            }

            _isMoving = true;

            _collectionAnimator.Move(
                target,
                localPosition,
                height,
                duration,
                success =>
                {
                    _isMoving = false;

                    onCompleted?.Invoke(success);
                });
        }
        
        public void CancelMove(object owner)
        {
            if (!ReferenceEquals(_owner, owner) ||
                !_isMoving)
            {
                return;
            }

            _collectionAnimator?.Cancel();
        }

        public void Collect(Collector collector)
        {
            if (collector == null)
            {
                return;
            }

            collector.RequestCollection(this);
        }

        public void CollectWithAnimation(
            Transform parent,
            Vector3 position,
            float height,
            float duration,
            Action onCompleted = null)
        {
            object owner = new object();

            bool fromStack = _stack != null;

            if (!TryClaim(owner, fromStack))
            {
                return;
            }

            Move(
                owner,
                parent,
                position,
                height,
                duration,
                success =>
                {
                    if (success)
                    {
                        onCompleted?.Invoke();
                    }

                    if (this != null)
                    {
                        ReleaseClaim(owner);
                    }
                });
        }
    }
}