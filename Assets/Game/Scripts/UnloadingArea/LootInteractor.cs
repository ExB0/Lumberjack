using System.Threading;
using Cysharp.Threading.Tasks;
using Loot;
using Player;
using UnityEngine;
namespace UnloadingArea
{
    public abstract class LootInteractor : MonoBehaviour
    {
        [SerializeField]
        protected float _jumpHeight = 2f;
        [SerializeField]
        protected float _duration = 0.3f;
        [SerializeField]
        protected float _betweenItemsDelay = 0.1f;
        private CancellationTokenSource _life;
        protected virtual void OnEnable()
        {
            _life = new CancellationTokenSource();
        }
        protected virtual void OnDisable()
        {
            _life?.Cancel();
            _life?.Dispose();
            _life = null;
        }
        protected async UniTask<bool> TransferOneAsync(BackpackStacks backpack,
                                                       LootRequirementBase requirement,
                                                       PlayerWallet wallet, CancellationToken token)
        {
            if (!isActiveAndEnabled || _life == null || backpack == null || requirement == null ||
                requirement.Remaining <= 0 ||
                !backpack.TryGetStack(requirement.LootType, out ResourceStack stack))
                return false;
            LootItem item = stack.PeekAvailable();
            if (item == null || !item.TryClaim(this, true))
                return false;
            int amount = Mathf.Min(item.Amount, requirement.Remaining);
            requirement.AddPending(amount);
            bool committed = false;
            using CancellationTokenSource linked =
                CancellationTokenSource.CreateLinkedTokenSource(token, _life.Token);
            try
            {
                if (!await item.MoveAsync(this, transform, Vector3.zero, _jumpHeight, _duration,
                                          linked.Token))
                    return false;
                linked.Token.ThrowIfCancellationRequested();
                if (item == null || stack == null || backpack == null || !CanCommit(wallet))
                    return false;
                // Commit is synchronous: no await between resource debit and reward.
                item.Consume(amount);
                requirement.ConfirmPending(amount);
                committed = true;
                if (item.Amount == 0)
                {
                    stack.Remove(item);
                    Destroy(item.gameObject);
                }
                OnAccepted(requirement, amount, wallet);
                backpack.NotifyResourceChanged(requirement.LootType);
                return true;
            }
            finally
            {
                if (!committed)
                    requirement.ConfirmPending(amount);
                if (item != null)
                {
                    item.ReleaseClaim(this);
                    if (item.Amount > 0 && stack != null)
                    {
                        item.transform.SetParent(stack.transform, true);
                        stack.Reflow();
                    }
                }
                if (stack != null && stack.IsEmpty && backpack != null)
                    backpack.RemoveStack(requirement.LootType);
            }
        }
        protected virtual bool CanCommit(PlayerWallet wallet) => true;
        protected abstract void OnAccepted(LootRequirementBase requirement, int amount,
                                           PlayerWallet wallet);
    }
}
