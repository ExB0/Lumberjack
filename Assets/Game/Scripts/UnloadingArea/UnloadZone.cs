using System.Collections;
using System.Collections.Generic;

using UnityEngine;

using Animations;
using Loot;
using Levels;

using UI;
using Player;

namespace UnloadingArea
{
    public class UnloadZone : MonoBehaviour
    {
        [SerializeField] private AppearEffect _appearEffect;

        [Header("Level")]
        [SerializeField] private LevelCompletionTracker _levelCompletionTracker;

        [Header("Requirements")]
        [SerializeField]
        private List<UnloadRequirement> _requirements = new();

        [Header("Animation")]
        [SerializeField] private float _jumpHeight = 2f;
        [SerializeField] private float _duration = 0.3f;
        [SerializeField] private float _betweenItemsDelay = 0.1f;

        [Header("Filter")]
        [SerializeField] private LayerMask _collectorLayer;

        private UnloadingAreaImpacter _unloadingAreaImpacter;
        private UnloadRequirementView _requirementView;
        private Coroutine _coroutine;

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
            if (!TryGetUnloadingAreaImpacter(other, out var impacter))
                return;

            _unloadingAreaImpacter = impacter;
            StartUnload();
        }

        private void OnTriggerStay(Collider other)
        {
            if (!TryGetUnloadingAreaImpacter(other, out _))
                return;

            if (_unloadingAreaImpacter == null)
                return;

            StartUnload();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!TryGetUnloadingAreaImpacter(other, out var impacter))
                return;

            if (impacter != _unloadingAreaImpacter)
                return;

            _unloadingAreaImpacter = null;

            if (_coroutine != null)
            {
                StopCoroutine(_coroutine);
                _coroutine = null;
            }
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

                StartItemUnloadAnimation(item, requirement);

                yield return new WaitForSeconds(_betweenItemsDelay);
            }

            while (AnyItemsInFlight())
                yield return null;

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

        private bool HasItemsInBackpack(LootType lootType)
        {
            var backpack = _unloadingAreaImpacter?.BackpackStacks;
            return backpack != null
                   && backpack.TryGetStack(lootType, out ResourceStack stack)
                   && stack.Count > 0;
        }

        private bool AnyItemsInFlight()
        {
            foreach (var requirement in _requirements)
            {
                if (requirement.UnloadingAmount > 0)
                    return true;
            }

            return false;
        }

        private bool AllRequirementsComplete()
        {
            foreach (var requirement in _requirements)
            {
                if (!requirement.IsComplete)
                    return false;
            }

            return true;
        }

        private LootItem GetItemFromStack(LootType lootType)
        {
            BackpackStacks backpack = _unloadingAreaImpacter.BackpackStacks;

            if (backpack == null)
                return null;

            if (!backpack.TryGetStack(lootType, out ResourceStack stack))
                return null;

            LootItem item = stack.Remove();

            if (item == null)
                return null;

            item.transform.SetParent(null);

            backpack.NotifyResourceChanged(lootType);

            if (stack.IsEmpty)
                backpack.RemoveStack(lootType);

            return item;
        }

        private void StartItemUnloadAnimation(LootItem item, UnloadRequirement requirement)
        {
            requirement.AddUnloading(item.Amount);

            item.CollectWithAnimation(transform, Vector3.zero, _jumpHeight, _duration,
                () => OnItemUnloaded(item, requirement));
        }

        private void OnItemUnloaded(LootItem item, UnloadRequirement requirement)
        {
            requirement.ConfirmUnloaded(item.Amount);

            if (_requirementView != null)
                _requirementView.OnItemUnloaded(item.Amount, _duration);

            Destroy(item.gameObject);
        }

        private void CompleteUnload()
        {
            if (!AllRequirementsComplete())
                return;

            Instantiate(_appearEffect).Play(transform.position);
            gameObject.SetActive(false);

            if (_levelCompletionTracker != null)
                _levelCompletionTracker.NotifyZoneCompleted();
        }
    }
}