using DG.Tweening;
using Player;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnloadingArea;
using UI;

namespace Interactables
{
    [RequireComponent(typeof(ListNecessarySupplies))]
    public class CampfireResourceTaker : LootInteractor
    {
        private const float MinimumTransferDelay = 0.01f;

        [Header("Visuals")]
        [Tooltip("Партикал, который зажжется после завершения разгрузки")]
        [SerializeField] private ParticleSystem _collectParticle;

        [Tooltip("Компонент для отображения текста требований (вешаем на объект с текстом)")]
        [SerializeField] private UnloadRequirementView _view;

        private UnloadingAreaImpacter _player;
        private List<UnloadRequirement> _requirements;
        private ListNecessarySupplies _listNecessarySupplies;
        private Collider _collider;
        private Tween _transferDelayTween;
        private int _requirementIndex;
        private bool _isRunning;

        public event Action<CampfireResourceTaker> Fired;

        public bool IsLit { get; private set; }

        protected override void OnDisable()
        {
            StopUnloading();
            base.OnDisable();
        }

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _listNecessarySupplies = GetComponent<ListNecessarySupplies>();

            _requirements = _listNecessarySupplies.Requirements;
        }

        private void OnEnable()
        {
            _collectParticle.Stop();
            _collectParticle.gameObject.SetActive(false);
        }

        private void OnTriggerEnter(Collider other) => TryStartUnloading(other);

        private void OnTriggerStay(Collider other) => TryStartUnloading(other);

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent(out UnloadingAreaImpacter player) && player == _player)
            {
                StopUnloading();
            }
        }

        private void TryStartUnloading(Collider other)
        {
            if (_isRunning || IsLit)
            {
                return;
            }

            if (!other.TryGetComponent(out UnloadingAreaImpacter player))
            {
                return;
            }

            if (AreRequirementsComplete())
            {
                return;
            }

            if (HasResourcesToUnload(player))
            {
                StartUnloading(player);
            }
        }

        private void StartUnloading(UnloadingAreaImpacter player)
        {
            _player = player;
            _requirementIndex = 0;
            _isRunning = true;

            if (_view != null)
            {
                _view.gameObject.SetActive(true);
                _view.Bind();
            }

            ProcessNextTransfer();
        }

        private void StopUnloading()
        {
            _isRunning = false;
            _transferDelayTween?.Kill();
            _transferDelayTween = null;
            _player = null;

            if (_view != null)
            {
                _view.gameObject.SetActive(false);
            }
        }

        private void ProcessNextTransfer()
        {
            _transferDelayTween = null;

            if (!_isRunning || _player == null || _player.BackpackStacks == null)
            {
                StopUnloading();
                return;
            }

            if (TryStartNextTransfer())
            {
                return;
            }

            FinishUnloading();
        }

        private bool TryStartNextTransfer()
        {
            while (TryGetNextRequirement(out UnloadRequirement requirement))
            {
                bool started = TryTransferOne(
                    _player.BackpackStacks,
                    requirement,
                    null,
                    OnTransferCompleted);

                if (!started)
                {
                    _requirementIndex++;
                    continue;
                }

                ScheduleNextTransfer();
                return true;
            }

            return false;
        }

        private bool TryGetNextRequirement(out UnloadRequirement requirement)
        {
            while (_requirementIndex < _requirements.Count)
            {
                requirement = _requirements[_requirementIndex];

                if (requirement == null || requirement.IsComplete)
                {
                    _requirementIndex++;
                    continue;
                }

                int availableAmount = _player.BackpackStacks.GetAmount(requirement.LootType);

                if (availableAmount <= 0)
                {
                    _requirementIndex++;
                    continue;
                }

                return true;
            }

            requirement = null;
            return false;
        }

        private void ScheduleNextTransfer()
        {
            if (!_isRunning)
            {
                return;
            }

            float delay = Mathf.Max(MinimumTransferDelay, BetweenItemsDelay);
            _transferDelayTween = DOVirtual.DelayedCall(delay, ProcessNextTransfer).SetRecyclable(false);
        }

        private void FinishUnloading()
        {
            if (HasActiveTransfers)
            {
                return;
            }

            _isRunning = false;
            _player = null;
            _collider.enabled = false;

            if (_collectParticle != null)
            {
                _collectParticle.gameObject.SetActive(true);
                _collectParticle.Play();
            }

            IsLit = true;
            Fired?.Invoke(this);
            _view.TurnOffText();
        }

        private bool AreRequirementsComplete()
        {
            foreach (UnloadRequirement requirement in _requirements)
            {
                if (requirement != null && !requirement.IsComplete)
                {
                    return false;
                }
            }
            return true;
        }

        private bool HasResourcesToUnload(UnloadingAreaImpacter player)
        {
            if (player == null || player.BackpackStacks == null)
            {
                return false;
            }

            foreach (UnloadRequirement requirement in _requirements)
            {
                if (requirement == null || requirement.IsComplete || requirement.Remaining <= 0)
                {
                    continue;
                }

                if (player.BackpackStacks.GetAmount(requirement.LootType) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        protected override void OnAccepted(LootRequirementBase requirement, int amount, PlayerWallet wallet)
        {
            if (requirement is not UnloadRequirement unloadRequirement)
            {
                return;
            }

            unloadRequirement.AddUnloaded(amount);

            if (_view != null)
            {
                _view.OnItemUnloaded(amount, Duration);
            }
        }

        private void OnTransferCompleted(bool success)
        {
            if (!_isRunning)
            {
                return;
            }

            if (!HasActiveTransfers && _requirementIndex >= _requirements.Count)
            {
                FinishUnloading();
            }
        }
    }
}