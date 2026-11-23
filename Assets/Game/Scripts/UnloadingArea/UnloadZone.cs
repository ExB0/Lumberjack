using Animations;
using Audio;
using Buildings;
using DG.Tweening;
using Environment;
using Player;
using System;
using System.Collections;
using System.Collections.Generic;
using UI;
using UnityEngine;
using UnloadingArea.Trading;

namespace UnloadingArea
{
    [RequireComponent(typeof(ListNecessarySupplies))]
    public class UnloadZone : LootInteractor
    {
        private const float MinimumTransferDelay = 0.01f;

        [Header("Build")]
        [SerializeField] private AppearEffect _appearEffect;
        [SerializeField] private BuildingUpgradeBoard _upgradeBoard;

        [Header("Level objective")]
        [Tooltip("ID of the BuildStructure objective credited by this zone. Leave empty to skip objective progress.")]
        [SerializeField] private string _objectiveId = "build_house";

        [Header("Detection")]
        [SerializeField] private LayerMask _collectorLayer;

        private UnloadRequirementView _view;
        private UnloadingAreaImpacter _player;
        private List<UnloadRequirement> _requirements;
        private ListNecessarySupplies _listNecessarySupplies;
        private Tween _transferDelayTween;
        private int _requirementIndex;
        private bool _isRunning;
        private bool _isCompleted;
        private AppearEffect _construction;
        private SoundEffecter _initialSoundEffect;
        private SoundEffecter _finalSoundEffect;

        public event Action<Trader> Loaded;
        public event Action<GameObject> Built;

        public GameObject BuiltStructure { get; private set; }

        public Trader BuiltTrader { get; private set; }

        public AppearEffect Construction => _construction;

        public string ObjectiveId => _objectiveId;

        private void Awake()
        {
            _view = GetComponent<UnloadRequirementView>();
            _listNecessarySupplies = GetComponent<ListNecessarySupplies>();

            _requirements = _listNecessarySupplies.Requirements;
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

        public void SetSoundEffects(SoundEffecter initialSoundEffect, SoundEffecter finalSoundEffect)
        {
            _initialSoundEffect = initialSoundEffect;
            _finalSoundEffect = finalSoundEffect;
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
                _view.OnItemUnloaded(amount, Duration);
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

            _player = null;
            _requirementIndex = 0;
        }

        private void ProcessNextTransfer()
        {
            _transferDelayTween = null;

            if (!CanProcessTransfers())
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

        private bool CanProcessTransfers()
        {
            return _isRunning &&
                   _player != null &&
                   _player.BackpackStacks != null;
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

        private bool TryGetNextRequirement(
            out UnloadRequirement requirement)
        {
            while (_requirementIndex < _requirements.Count)
            {
                requirement =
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

                return true;
            }

            requirement = null;
            return false;
        }

        private void OnTransferCompleted(bool success)
        {
            if (!_isRunning)
            {
                return;
            }

            if (!HasActiveTransfers &&
                _requirementIndex >= _requirements.Count)
            {
                FinishUnloading();
            }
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
            if (HasActiveTransfers)
            {
                return;
            }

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

            _construction =
               Instantiate(_appearEffect);

            _construction.SetBackpackStacks(_player.BackpackStacks, _upgradeBoard);
            if (_construction.TryGetComponent(out TradingTable table))
                table.ConfigureRewards(_player.PlayerWallet, _player.RewardPool);


            _isCompleted = true;
            _player = null;

            if (_initialSoundEffect != null)
                _initialSoundEffect.Play();

            _construction.Play(transform.position,GetBuildingRotation(),OnStructureCreated);

            if (_finalSoundEffect != null)
                _finalSoundEffect.Play();

            StartCoroutine(WaitSound());

            gameObject.SetActive(false);
        }

        private IEnumerator WaitSound()
        {
            yield return new WaitForSeconds(1);

            if (_initialSoundEffect != null)
                _initialSoundEffect.Stop();
        }

        public Quaternion GetBuildingRotation()
        {
            Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up);
            return right.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(Vector3.Cross(right.normalized, Vector3.up), Vector3.up)
                : Quaternion.identity;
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

        private void OnStructureCreated(GameObject instance)
        {
            BuiltStructure = instance != null ? instance : _construction.gameObject;
            BuiltTrader = BuiltStructure.GetComponentInChildren<Trader>(true);
            if (BuiltTrader != null)
                Loaded?.Invoke(BuiltTrader);
            //BuiltStructure.transform.SetParent();
            if (BuiltStructure.TryGetComponent(out UpgradableBuilding upgradableBuilding))
            {
                _upgradeBoard.SetUpgradableBuilding(upgradableBuilding);
            }

            Built?.Invoke(BuiltStructure);
        }
    }
}