using System;
using UnityEngine;
using Player;
using UI;
using Animations;

namespace Loot
{
    [RequireComponent(typeof(Collider), typeof(CollectionAnimator), typeof(LevitationAnimation))]
    public class LootItem : MonoBehaviour
    {
        private const float MinimumHeight = 0.02f;

        [SerializeField] private LootType _lootType;
        [SerializeField, Min(1)] private int _amount = 1;

        private Collider _collider;
        private CollectionAnimator _collectionAnimator;
        private LevitationAnimation _levitationAnimation;
        private Rigidbody _rigidbody;

        private object _owner;
        private ResourceStack _stack;
        private bool _isMoving;
        private bool _initialKinematicState;
        private bool _isReady;

        public float Height { get; private set; }

        public LootType LootType =>
            _lootType;

        public int Amount =>
            _amount;

        public bool IsCollecting =>
            _owner != null || _isMoving;

        public bool IsAvailable =>
            IsReady() && _stack == null;

        public bool CanTransfer =>
            IsReady() && _stack != null;

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _rigidbody = GetComponent<Rigidbody>();
            _collectionAnimator = GetComponent<CollectionAnimator>();
            _levitationAnimation = GetComponent<LevitationAnimation>();

            ValidateComponents();

            if (_rigidbody != null)
            {
                _initialKinematicState = _rigidbody.isKinematic;
            }

            Height = Mathf.Max(MinimumHeight, _collider.bounds.size.y);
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

            bool canClaim = fromStack ? CanTransfer : IsAvailable;

            if (!canClaim)
            {
                return false;
            }

            _owner = owner;

            SetKinematic(true);
            SetColliderEnabled(false);

            return true;
        }

        public void ReleaseClaim(object owner)
        {
            if (!ReferenceEquals(_owner, owner))
            {
                return;
            }

            _owner = null;

            UpdateFreeState();
        }

        public void SetStack(ResourceStack stack)
        {
            _stack = stack;

            UpdateFreeState();
        }

        public void Consume(int amount)
        {
            _amount = Mathf.Max(0, _amount - Mathf.Max(0, amount));
        }

        public void Move(
            object owner,
            Transform target,
            Vector3 localPosition,
            float height,
            float duration,
            Action<bool> onCompleted = null)
        {
            if (!ReferenceEquals(_owner, owner) || _isMoving || _collectionAnimator == null)
            {
                onCompleted?.Invoke(false);
                return;
            }

            _isMoving = true;

            _collectionAnimator.Move(target, localPosition, height, duration, success =>
                {
                    _isMoving = false;

                    onCompleted?.Invoke(success);

                    if (!success ||
                        _collectionAnimator == null)
                    {
                        return;
                    }

                    _collectionAnimator.PlayCollectionPulse();
                });
        }

        public void CancelMove(object owner)
        {
            if (!ReferenceEquals(_owner, owner) || !_isMoving)
            {
                return;
            }

            _collectionAnimator.Cancel();
        }

        public void StopLevitating()
        {
            if (_levitationAnimation == null)
            {
                return;
            }

            _levitationAnimation.Stop();
        }

        private void UpdateFreeState()
        {
            bool isFree = _stack == null && _owner == null && _amount > 0;

            SetKinematic(!isFree || _initialKinematicState);
            SetColliderEnabled(isFree);
        }

        private void SetKinematic(bool value)
        {
            if (_rigidbody != null)
            {
                _rigidbody.isKinematic = value;
            }
        }

        private void SetColliderEnabled(bool value)
        {
            if (_collider != null)
            {
                _collider.enabled = value;
            }
        }

        private bool IsReady()
        {
            return isActiveAndEnabled && _amount > 0 && !IsCollecting;
        }

        private void ValidateComponents()
        {
            if (_collider == null)
            {
                Debug.LogError($"{name}: Collider missing.", this);
            }

            if (_collectionAnimator == null)
            {
                Debug.LogError($"{name}: CollectionAnimator missing.", this);
            }

            if (_levitationAnimation == null)
            {
                Debug.LogError($"{name}: LevitationAnimation missing.", this);
            }
        }
    }
}