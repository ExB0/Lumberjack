using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Animations;
using Levels;
using Loot;
using Player;
using UI;

namespace UnloadingArea
{
    public class UnloadZone : LootInteractor
    {
        [SerializeField] private AppearEffect _appearEffect;
        [SerializeField] private LevelCompletionTracker _levelCompletionTracker;
        [SerializeField] private List<UnloadRequirement> _requirements = new();
        [SerializeField] private LayerMask _collectorLayer;

        private UnloadRequirementView _requirementView;

        protected override IReadOnlyList<ILootRequirement> Requirements => 
            _requirements;

        private void Awake()
        {
            _requirementView = GetComponent<UnloadRequirementView>();

            if (_requirementView == null)
            {
                Debug.LogError($"[{nameof(UnloadZone)}] _requirementView is not assigned.", this);
                return;
            }

            _requirementView.Bind(_requirements);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (TryGetUnloadingAreaImpacter(other, out var impacter) == false)
                return;

            _unloadingAreaImpacter = impacter;
            StartUnload();
        }

        private void OnTriggerStay(Collider other)
        {
            if (TryGetUnloadingAreaImpacter(other, out _) == false)
                return;

            if (_unloadingAreaImpacter == null)
                return;

            StartUnload();
        }

        private void OnTriggerExit(Collider other)
        {
            if (TryGetUnloadingAreaImpacter(other, out var impacter) == false)
                return;

            if (impacter != _unloadingAreaImpacter)
                return;

            _unloadingAreaImpacter = null;
            StopInteractionCoroutine();
        }

        protected override void OnItemAnimationComplete(LootItem item, ILootRequirement requirement)
        {
            UnloadRequirement unloadRequirement = (UnloadRequirement)requirement;

            unloadRequirement.ConfirmUnloaded(item.Amount);

            if (_requirementView != null)
                _requirementView.OnItemUnloaded(item.Amount, _duration);

            Destroy(item.gameObject);
        }

        private bool TryGetUnloadingAreaImpacter(Collider other, out UnloadingAreaImpacter impacter)
        {
            impacter = null;

            if (((1 << other.gameObject.layer) & _collectorLayer) == 0)
                return false;

            return other.TryGetComponent(out impacter);
        }

        private void StartUnload()
        {
            if (_coroutine != null)
                return;

            if (AllRequirementsComplete())
                return;

            _coroutine = StartCoroutine(TryUnload());
        }

        private IEnumerator TryUnload()
        {
            while (true)
            {
                UnloadRequirement requirement = FindNextRequirement();

                if (requirement == null)
                    break;

                LootItem item = GetItemFromStack(requirement.LootType);

                if (item == null)
                    break;

                StartItemAnimation(item, requirement);

                yield return new WaitForSeconds(_betweenItemsDelay);
            }

            yield return WaitForItemsInFlight();

            CompleteUnload();

            _coroutine = null;
        }

        private UnloadRequirement FindNextRequirement()
        {
            if (_unloadingAreaImpacter == null)
                return null;

            foreach (var requirement in _requirements)
            {
                if (requirement.IsComplete)
                    continue;

                if (HasItemsInBackpack(requirement.LootType))
                    return requirement;
            }

            return null;
        }

        private bool AllRequirementsComplete()
        {
            foreach (var requirement in _requirements)
            {
                if (requirement.IsComplete == false)
                    return false;
            }

            return true;
        }

        private void CompleteUnload()
        {
            if (AllRequirementsComplete() == false)
                return;

            Instantiate(_appearEffect).Play(transform.position);
            gameObject.SetActive(false);

            if (_levelCompletionTracker != null)
                _levelCompletionTracker.NotifyZoneCompleted();
        }
    }
}