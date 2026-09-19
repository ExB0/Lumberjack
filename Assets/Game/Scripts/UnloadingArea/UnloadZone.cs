using System;
using System.Collections.Generic;
using System.Threading;
using Animations;
using Cysharp.Threading.Tasks;
using Levels;
using Player;
using UI;
using UnityEngine;
namespace UnloadingArea
{
    public class UnloadZone : LootInteractor
    {
        [SerializeField]
        private AppearEffect _appearEffect;
        [SerializeField]
        private LevelCompletionTracker _levelCompletionTracker;
        [SerializeField]
        private List<UnloadRequirement> _requirements = new();
        [SerializeField]
        private LayerMask _collectorLayer;
        private UnloadRequirementView _view;
        private UnloadingAreaImpacter _player;
        private CancellationTokenSource _operation;
        private bool _running;
        private bool _completed;
        public Trader BuiltTrader { get; private set; }
        public event Action<Trader> TraderBuilt;
        private void Awake()
        {
            _view = GetComponent<UnloadRequirementView>();
            if (_view != null)
                _view.Bind(_requirements);
        }
        protected override void OnDisable()
        {
            _operation?.Cancel();
            _player = null;
            base.OnDisable();
        }
        private void OnTriggerEnter(Collider other) => TryStart(other);
        private void OnTriggerStay(Collider other) => TryStart(other);
        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent(out UnloadingAreaImpacter player) && player == _player)
            {
                _player = null;
                _operation?.Cancel();
            }
        }
        private void TryStart(Collider other)
        {
            if (_completed || _running ||
                ((_collectorLayer.value & (1 << other.gameObject.layer)) == 0))
                return;
            if (!other.TryGetComponent(out UnloadingAreaImpacter player))
                return;
            bool complete = true;
            bool hasItems = false;
            foreach (UnloadRequirement requirement in _requirements)
            {
                if (requirement == null || requirement.IsComplete)
                    continue;
                complete = false;
                if (requirement.Remaining > 0 &&
                    player.BackpackStacks.GetAmount(requirement.LootType) > 0)
                    hasItems = true;
            }
            if (!complete && !hasItems)
                return;
            _player = player;
            _operation = new CancellationTokenSource();
            RunAsync(player, _operation).Forget();
        }
        private async UniTask RunAsync(UnloadingAreaImpacter player,
                                       CancellationTokenSource operation)
        {
            _running = true;
            try
            {
                await UniTask.Yield(PlayerLoopTiming.Update, operation.Token);
                foreach (UnloadRequirement r in _requirements)
                {
                    while (r != null && r.Remaining > 0 && player != null)
                    {
                        if (!await TransferOneAsync(player.BackpackStacks, r, null,
                                                    operation.Token))
                            break;
                        await UniTask.Delay(
                            TimeSpan.FromSeconds(Mathf.Max(0.01f, _betweenItemsDelay)),
                            cancellationToken: operation.Token);
                    }
                }
                operation.Token.ThrowIfCancellationRequested();
                foreach (UnloadRequirement r in _requirements)
                    if (r != null && !r.IsComplete)
                        return;
                if (_appearEffect == null)
                {
                    Debug.LogError("UnloadZone: assign Appear Effect.", this);
                    return;
                }
                _completed = true;
                AppearEffect effect = Instantiate(_appearEffect);
                effect.Play(transform.position, OnBuilt);
                gameObject.SetActive(false);
                if (_levelCompletionTracker != null)
                    _levelCompletionTracker.NotifyZoneCompleted();
            }
            catch (OperationCanceledException) when (operation.IsCancellationRequested)
            {
            }
            finally
            {
                if (_operation == operation)
                    _operation = null;
                operation.Dispose();
                _running = false;
            }
        }
        private void OnBuilt(GameObject instance)
        {
            if (this == null || instance == null)
                return;
            BuiltTrader = instance.GetComponentInChildren<Trader>(true);
            if (BuiltTrader != null)
                TraderBuilt?.Invoke(BuiltTrader);
        }
        protected override void OnAccepted(LootRequirementBase requirement, int amount,
                                           PlayerWallet wallet)
        {
            // Base transfer already released the reservation.
            ((UnloadRequirement)requirement).AddUnloaded(amount);
            if (_view != null)
                _view.OnItemUnloaded(amount, _duration);
        }
    }
}
