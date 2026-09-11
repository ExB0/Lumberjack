using System.Collections;
using UnityEngine;
using Animations;
using Loot;
using UI;

namespace Player
{
    public class UnloadZone : MonoBehaviour
    {
        [SerializeField] private AppearEffect _appearEffect;
        
        [Header("Unload Settings")]
        [SerializeField] private LootType _lootType;
        [SerializeField] private int _requiredAmount = 10;

        [Header("Animation")]
        [SerializeField] private float _jumpHeight = 2f;
        [SerializeField] private float _duration = 0.3f;
        [SerializeField] private float _betweenItemsDelay = 0.1f;

        [Header("Filter")]
        [SerializeField]
        private LayerMask _collectorLayer;

        private UnloadingAreaImpacter _unloadingAreaImpacter;
        private Coroutine _coroutine;
        private Placeholder _placeholder;
        private RequirementText _requirementText;
        private int _unloadedAmount;
        private int _unloadingAmount;
        private float _multiplierPlaceholderDuration;

        private void Awake()
        {
            _placeholder = GetComponentInChildren<Placeholder>();
            _requirementText = GetComponentInChildren<RequirementText>();
            _multiplierPlaceholderDuration = 0.75f;

            if (_placeholder == null)
            {
                Debug.LogWarning("Placeholder == null");
                return;
            }

            if (_requirementText == null)
            {
                Debug.LogWarning("RequirementText == null");
                return;
            }

            _placeholder.SetMaxValue(_requiredAmount);
        }

        private void Start()
        {
            if (_requirementText == null)
            {
                Debug.LogWarning("RequirementText == null");
                return;
            }

            _requirementText.SetResourceName(_lootType);
            _requirementText.SetStartRequiredAmount(_requiredAmount);
            _requirementText.UpdateDisplay(0);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (TryGetUnloadingAreaImpacter(other, out UnloadingAreaImpacter unloadingAreaImpacter) == false)
                return;

            _unloadingAreaImpacter = unloadingAreaImpacter;

            StartUnload();
        }

        private void OnTriggerStay(Collider other)
        {
            if (TryGetUnloadingAreaImpacter(other, out UnloadingAreaImpacter _) == false)
                return;

            if (_unloadingAreaImpacter == null)
                return;

            StartUnload();
        }

        private void OnTriggerExit(Collider other)
        {
            if (TryGetUnloadingAreaImpacter(other, out UnloadingAreaImpacter unloadingAreaImpacter) == false)
                return;

            if (unloadingAreaImpacter != _unloadingAreaImpacter)
                return;

            _unloadingAreaImpacter = null;

            if (_coroutine != null)
            {
                StopCoroutine(_coroutine);
                _coroutine = null;
            }
        }

        private bool TryGetUnloadingAreaImpacter(Collider other, out UnloadingAreaImpacter unloadingAreaImpacter)
        {
            unloadingAreaImpacter = null;

            if (((1 << other.gameObject.layer) & _collectorLayer) == 0)
                return false;

            if (other.TryGetComponent(out unloadingAreaImpacter) == false)
                return false;

            return true;
        }

        private void StartUnload()
        {
            if (_coroutine != null)
                return;

            if (_unloadedAmount >= _requiredAmount)
                return;

            _coroutine = StartCoroutine(TryUnload());
        }

        private IEnumerator TryUnload()
        {
            while (CanUnload())
            {
                LootItem item = GetItemFromStack();

                if (item == null)
                    break;

                StartItemUnloadAnimation(item);

                yield return new WaitForSeconds(_betweenItemsDelay);
            }

            while (_unloadingAmount > 0)
                yield return null;

            CompleteUnload();

            _coroutine = null;
        }

        private bool CanUnload()
        {
            if (_unloadingAreaImpacter == null)
                return false;

            int totalAmount = _unloadedAmount + _unloadingAmount;

            if (totalAmount >= _requiredAmount)
                return false;

            var backpack = _unloadingAreaImpacter.BackpackStacks;

            if (backpack == null)
                return false;

            return backpack.TryGetStack(_lootType, out ResourceStack stack)
                   && stack.Count > 0;
        }

        private LootItem GetItemFromStack()
        {
            BackpackStacks backpack = _unloadingAreaImpacter.BackpackStacks;

            if (backpack == null)
                return null;

            if (backpack.TryGetStack(_lootType, out ResourceStack stack) == false)
                return null;

            LootItem item = stack.Remove();

            if (item == null)
                return null;

            item.transform.SetParent(null);

            backpack.NotifyResourceChanged(_lootType);

            if (stack.IsEmpty)
                backpack.RemoveStack(_lootType);

            return item;
        }

        private void StartItemUnloadAnimation(LootItem item)
        {
            _unloadingAmount += item.Amount;

            item.CollectWithAnimation(transform, Vector3.zero, _jumpHeight, _duration, () =>
            OnItemUnloaded(item));
        }

        private void OnItemUnloaded(LootItem item)
        {
            _unloadingAmount -= item.Amount;
            _unloadedAmount += item.Amount;

            if (_unloadedAmount > _requiredAmount)
                _unloadedAmount = _requiredAmount;

            if (_requirementText != null)
                _requirementText.UpdateDisplay(_unloadedAmount);

            if (_placeholder != null)
                _placeholder.AddAmountSmooth(item.Amount, _duration * _multiplierPlaceholderDuration);

            Destroy(item.gameObject);
        }

        private void CompleteUnload()
        {
            if (_unloadedAmount >= _requiredAmount)
            {
                Instantiate(_appearEffect).Play(transform.position);

                gameObject.SetActive(false);
            }
        }
    }
}