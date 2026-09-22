using System;

using UnityEngine;

using Loot;
using Player;

namespace UnloadingArea
{
    public abstract class LootInteractor : MonoBehaviour
    {
        private const float MinimumDuration = 0.01f;

        [Header("Transfer Animation")]
        [SerializeField, Min(0f)] private float _jumpHeight = 2f;
        [SerializeField, Min(MinimumDuration)] private float _duration = 0.3f;
        [SerializeField, Min(MinimumDuration)] private float _betweenItemsDelay = 0.1f;

        private LootItem _activeItem;
        private bool _isTransferring;

        protected float Duration => _duration;
        protected float BetweenItemsDelay => _betweenItemsDelay;

        protected virtual void OnDisable()
        {
            CancelTransfer();
        }

        protected bool TryTransferOne(
            BackpackStacks backpack,
            LootRequirementBase requirement,
            PlayerWallet wallet,
            Action<bool> onCompleted = null)
        {
            if (_isTransferring ||
                !isActiveAndEnabled ||
                backpack == null ||
                requirement == null ||
                requirement.Remaining <= 0)
            {
                onCompleted?.Invoke(false);
                return false;
            }

            if (!backpack.TryGetStack(
                    requirement.LootType,
                    out ResourceStack stack))
            {
                onCompleted?.Invoke(false);
                return false;
            }

            LootItem item = stack.PeekAvailable();

            if (item == null ||
                !item.TryClaim(this, true))
            {
                onCompleted?.Invoke(false);
                return false;
            }

            int amount = Mathf.Min(
                item.Amount,
                requirement.Remaining);

            if (amount <= 0)
            {
                item.ReleaseClaim(this);

                onCompleted?.Invoke(false);
                return false;
            }

            requirement.AddPending(amount);

            _activeItem = item;
            _isTransferring = true;

            item.Move(
                this,
                transform,
                Vector3.zero,
                _jumpHeight,
                _duration,
                success =>
                {
                    CompleteTransfer(
                        backpack,
                        stack,
                        item,
                        requirement,
                        wallet,
                        amount,
                        success,
                        onCompleted);
                });

            return true;
        }

        protected void CancelTransfer()
        {
            if (!_isTransferring ||
                _activeItem == null)
            {
                return;
            }

            _activeItem.CancelMove(this);
        }

        protected virtual bool CanCommit(
            PlayerWallet wallet)
        {
            return true;
        }

        protected abstract void OnAccepted(
            LootRequirementBase requirement,
            int amount,
            PlayerWallet wallet);

        private void CompleteTransfer(
            BackpackStacks backpack,
            ResourceStack stack,
            LootItem item,
            LootRequirementBase requirement,
            PlayerWallet wallet,
            int amount,
            bool movementCompleted,
            Action<bool> onCompleted)
        {
            bool isCommitted = false;

            if (movementCompleted &&
                isActiveAndEnabled &&
                item != null &&
                stack != null &&
                backpack != null &&
                CanCommit(wallet))
            {
                item.Consume(amount);

                requirement.ConfirmPending(amount);

                isCommitted = true;

                if (item.Amount <= 0)
                {
                    stack.Remove(item);

                    item.ReleaseClaim(this);

                    Destroy(item.gameObject);
                }

                OnAccepted(
                    requirement,
                    amount,
                    wallet);

                backpack.NotifyResourceChanged(
                    requirement.LootType);
            }

            if (!isCommitted)
            {
                requirement.ConfirmPending(amount);
            }

            if (item != null)
            {
                item.ReleaseClaim(this);

                if (item.Amount > 0 &&
                    stack != null)
                {
                    item.transform.SetParent(
                        stack.transform,
                        true);

                    stack.Reflow();
                }
            }

            if (stack != null &&
                stack.IsEmpty &&
                backpack != null)
            {
                backpack.RemoveStack(
                    requirement.LootType);
            }

            _activeItem = null;
            _isTransferring = false;

            onCompleted?.Invoke(isCommitted);
        }
    }
}