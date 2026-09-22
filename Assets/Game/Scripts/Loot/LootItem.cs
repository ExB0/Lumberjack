using System;

using UnityEngine;

using Player;

using UI;

namespace Loot
{
    [RequireComponent(typeof(Collider), typeof(CollectionAnimator))]
    public class LootItem : MonoBehaviour
    {
<<<<<<< Updated upstream
        private const float MinimumHeight = 0.02f;

=======
>>>>>>> Stashed changes
        [SerializeField] private LootType _lootType;
        [SerializeField, Min(1)] private int _amount = 1;

        private Collider _collider;
<<<<<<< Updated upstream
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
=======
        private CollectionAnimator _animation;
        private Rigidbody _body;

        private object _owner;
        private ResourceStack _stack;
        private bool _moving;
        private bool _worldKinematic;

        public float Height { get; private set; }

        public LootType LootType =>
            _lootType;

        public int Amount =>
            _amount;

        public bool IsCollecting =>
            _owner != null || _moving;

        public bool IsAvailable =>
            IsFree && _stack == null;

        public bool CanTransfer =>
            IsFree && _stack != null;

        private bool IsFree =>
            isActiveAndEnabled && _amount > 0 && _owner == null && !_moving;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _collider = GetComponent<Collider>();
            _animation = GetComponent<CollectionAnimator>();

            if (_body != null)
                _worldKinematic = _body.isKinematic;

            Height = Mathf.Max(0.02f, _collider.bounds.size.y);
>>>>>>> Stashed changes
        }

        private void OnDisable()
        {
<<<<<<< Updated upstream
            _collectionAnimator?.Cancel();
            _isMoving = false;
        }

        public void Initialize(LootType type, int amount)
=======
            if (_animation != null)
                _animation.Cancel();
        }

        public void Init(LootType type, int amount)
>>>>>>> Stashed changes
        {
            _lootType = type;
            _amount = Mathf.Max(1, amount);
        }

        public bool TryClaim(object owner, bool fromStack = false)
        {
            if (owner == null)
<<<<<<< Updated upstream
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
=======
                return false;

            bool canClaim = fromStack ? CanTransfer : IsAvailable;
            if (!canClaim)
                return false;

            _owner = owner;
            UpdateBody();
            UpdateCollider();
>>>>>>> Stashed changes

            return true;
        }

        public void ReleaseClaim(object owner)
        {
            if (!ReferenceEquals(_owner, owner))
            {
                return;
<<<<<<< Updated upstream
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
=======

            _owner = null;
            UpdateBody();
            UpdateCollider();
>>>>>>> Stashed changes
        }

        public void SetStack(ResourceStack stack)
        {
            _stack = stack;
<<<<<<< Updated upstream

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
=======
            UpdateCollider();
        }

        public void Consume(int amount) =>
            _amount = Mathf.Max(0, _amount - Mathf.Max(0, amount));

        public async UniTask<bool> MoveAsync(
            object owner, Transform target, Vector3 localPosition,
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

        public void Collect(Collector collector) =>
            collector?.RequestCollection(this);

        public void CollectWithAnimation(
            Transform parent, Vector3 position, float height,
            float duration, Action onComplete = null)
        {
            AnimateToStackAsync(parent, position, height, duration, onComplete).Forget();
        }

        private async UniTask AnimateToStackAsync(
            Transform parent, Vector3 position, float height,
            float duration, Action callback)
        {
            object owner = new object();

            if (!TryClaim(owner, fromStack: _stack != null))
                return;

            try
            {
                bool moved = await MoveAsync(
                    owner, parent, position, height, duration,
                    this.GetCancellationTokenOnDestroy());

                if (moved)
                    callback?.Invoke();
            }
            catch (OperationCanceledException)
            {
                // предмет уничтожен или отменЄн Ч молча выходим
            }
            finally
            {
                if (this != null)
                    ReleaseClaim(owner);
>>>>>>> Stashed changes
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

        // --- состо€ние ---

        private void UpdateBody()
        {
            if (_body == null)
                return;

            bool inWorld = _stack == null && _amount > 0 && _owner == null;
            _body.isKinematic = !inWorld || _owner != null
                ? true
                : _worldKinematic;
        }

        private void UpdateCollider()
        {
            if (_collider == null)
                return;

            _collider.enabled = _stack == null && _owner == null && _amount > 0;
        }
    }
}