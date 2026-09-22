using System;
using System.Collections.Generic;

using UnityEngine;

using DG.Tweening;

using Animations;
using Levels;
using Player;
using UI;

namespace UnloadingArea
{
    public class UnloadZone : LootInteractor
    {
        private const float MinimumTransferDelay = 0.01f;

        [Header("Build")]
        [SerializeField] private AppearEffect _appearEffect;
        [SerializeField] private LevelCompletionTracker _levelCompletionTracker;

        [Header("Requirements")]
        [SerializeField] private List<UnloadRequirement> _requirements = new();

        [Header("Detection")]
        [SerializeField] private LayerMask _collectorLayer;

        private UnloadRequirementView _view;
        private UnloadingAreaImpacter _player;
        private Tween _transferDelayTween;
        private int _requirementIndex;
        private bool _isRunning;
        private bool _isCompleted;

        public event Action<Trader> TraderBuilt;

        public Trader BuiltTrader { get; private set; }

        private void Awake()
        {
            _view = GetComponent<UnloadRequirementView>();

            if (_view != null)
            {
                _view.Bind(_requirements);
            }
        }

        protected override void OnDisable()
        {
            StopUnloading();

            base.OnDisable();
        }

        private void OnTriggerEnter(Collider other)
        {
            TryStartUnloading(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryStartUnloading(other);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.TryGetComponent(
                    out UnloadingAreaImpacter player))
            {
                return;
            }

            if (player != _player)
            {
                return;
            }

            StopUnloading();
        }

        protected override void OnAccepted(
            LootRequirementBase requirement,
            int amount,
            PlayerWallet wallet)
        {
            if (requirement is not UnloadRequirement unloadRequirement)
            {
                return;
            }

            unloadRequirement.AddUnloaded(amount);

            if (_view != null)
            {
                _view.OnItemUnloaded(
                    amount,
                    Duration);
            }
        }

        private void TryStartUnloading(Collider other)
        {
            if (_isCompleted || _isRunning)
            {
                return;
            }

            if (!IsCollectorLayer(other.gameObject.layer))
            {
                return;
            }

            if (!other.TryGetComponent(
                    out UnloadingAreaImpacter player))
            {
                return;
            }

            if (AreRequirementsComplete())
            {
                StartUnloading(player);
                return;
            }

            if (!HasResourcesToUnload(player))
            {
                return;
            }

            StartUnloading(player);
        }

        private void StartUnloading(
            UnloadingAreaImpacter player)
        {
            if (player == null)
            {
                return;
            }

            _player = player;
            _requirementIndex = 0;
            _isRunning = true;

            ProcessNextTransfer();
        }

        private void StopUnloading()
        {
            _isRunning = false;

            _transferDelayTween?.Kill();
            _transferDelayTween = null;

            CancelTransfer();

            _player = null;
            _requirementIndex = 0;
        }

        private void ProcessNextTransfer()
        {
            _transferDelayTween = null;

            if (!_isRunning || _player == null)
            {
                StopUnloading();
                return;
            }

            while (_requirementIndex < _requirements.Count)
            {
                UnloadRequirement requirement =
                    _requirements[_requirementIndex];

                if (requirement == null ||
                    requirement.IsComplete)
                {
                    _requirementIndex++;
                    continue;
                }

                int availableAmount =
                    _player.BackpackStacks.GetAmount(
                        requirement.LootType);

                if (availableAmount <= 0)
                {
                    _requirementIndex++;
                    continue;
                }

                TryTransferOne(
                    _player.BackpackStacks,
                    requirement,
                    null,
                    OnTransferCompleted);

                return;
            }

            FinishUnloading();
        }

        private void OnTransferCompleted(bool success)
        {
            if (!_isRunning)
            {
                return;
            }

            if (!success)
            {
                _requirementIndex++;

                ProcessNextTransfer();

                return;
            }

            UnloadRequirement requirement =
                GetCurrentRequirement();

            if (requirement == null ||
                requirement.IsComplete ||
                _player == null ||
                _player.BackpackStacks.GetAmount(
                    requirement.LootType) <= 0)
            {
                _requirementIndex++;
            }

            ScheduleNextTransfer();
        }

        private void ScheduleNextTransfer()
        {
            if (!_isRunning)
            {
                return;
            }

            float delay = Mathf.Max(
                MinimumTransferDelay,
                BetweenItemsDelay);

            _transferDelayTween = DOVirtual
                .DelayedCall(
                    delay,
                    ProcessNextTransfer)
                .SetRecyclable(false);
        }

        private void FinishUnloading()
        {
            _isRunning = false;

            if (!AreRequirementsComplete())
            {
                _player = null;
                return;
            }

            CompleteZone();
        }

        private void CompleteZone()
        {
            if (_isCompleted)
            {
                return;
            }

            if (_appearEffect == null)
            {
                Debug.LogError(
                    "UnloadZone: AppearEffect is not assigned.",
                    this);

                _player = null;
                return;
            }

            _isCompleted = true;
            _player = null;

            AppearEffect effect =
                Instantiate(_appearEffect);

            effect.Play(
                transform.position,
                OnTraderCreated);

            if (_levelCompletionTracker != null)
            {
                _levelCompletionTracker.NotifyZoneCompleted();
            }

            gameObject.SetActive(false);
        }

        private bool AreRequirementsComplete()
        {
            foreach (UnloadRequirement requirement in _requirements)
            {
                if (requirement != null &&
                    !requirement.IsComplete)
                {
                    return false;
                }
            }

            return true;
        }

        private bool HasResourcesToUnload(
            UnloadingAreaImpacter player)
        {
            if (player == null ||
                player.BackpackStacks == null)
            {
                return false;
            }

            foreach (UnloadRequirement requirement in _requirements)
            {
                if (requirement == null ||
                    requirement.IsComplete ||
                    requirement.Remaining <= 0)
                {
                    continue;
                }

                int amount =
                    player.BackpackStacks.GetAmount(
                        requirement.LootType);

                if (amount > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsCollectorLayer(int layer)
        {
            return (_collectorLayer.value &
                    (1 << layer)) != 0;
        }

        private UnloadRequirement GetCurrentRequirement()
        {
            if (_requirementIndex < 0 ||
                _requirementIndex >= _requirements.Count)
            {
                return null;
            }

            return _requirements[_requirementIndex];
        }

        private void OnTraderCreated(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            BuiltTrader =
                instance.GetComponentInChildren<Trader>(true);

            if (BuiltTrader == null)
            {
                Debug.LogWarning(
                    "UnloadZone: built object does not contain Trader.",
                    this);

                return;
            }

            TraderBuilt?.Invoke(BuiltTrader);
        }
    }
}