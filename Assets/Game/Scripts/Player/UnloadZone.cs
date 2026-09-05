using Loot;
using System.Collections;
using UnityEngine;

namespace Player
{
    public class UnloadZone : MonoBehaviour
    {
        [Header("Unload Settings")]
        [SerializeField] private LootType _lootType;
        [SerializeField] private int _requiredAmount = 10;

        [Header("Animation")]
        [SerializeField] private float _jumpHeight = 2f;
        [SerializeField] private float _duration = 0.3f;
        [SerializeField] private float _betweenItemsDelay = 0.1f;

        private Collector _collector;
        private Coroutine _coroutine;

        private int _unloadedAmount;

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out Collector collector) == false)
                return;

            _collector = collector;

            StartUnload();
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.TryGetComponent(out Collector collector) == false)
                return;

            if (_collector == null)
                return;

            StartUnload();
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent(out Collector collector) == false)
                return;

            if (collector != _collector)
                return;

            _collector = null;

            if (_coroutine != null)
            {
                StopCoroutine(_coroutine);
                _coroutine = null;
            }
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

            CompleteUnload();
            _coroutine = null;
        }

        private bool CanUnload()
        {
            return _collector != null && _unloadedAmount < _requiredAmount;
        }

        private LootItem GetItemFromStack()
        {
            BackpackStacks backpack =
                _collector.BackpackStacks;

            if (backpack == null)
                return null;

            if (backpack.TryGetStack(_lootType, out ResourceStack stack) == false)
                return null;

            LootItem item = stack.Remove();

            if (item == null)
                return null;

            backpack.NotifyResourceChanged(_lootType);

            if (stack.IsEmpty)
                backpack.RemoveStack(_lootType);

            return item;
        }

        private void StartItemUnloadAnimation(LootItem item)
        {
            item.CollectWithAnimation(transform, Vector3.zero, _jumpHeight, _duration, () => 
            OnItemUnloaded(item));
        }

        private void OnItemUnloaded(LootItem item)
        {
            _unloadedAmount += item.Amount;

            Debug.Log($"Unloaded {_lootType}: {_unloadedAmount}/{_requiredAmount}");

            Destroy(item.gameObject);
        }

        private void CompleteUnload()
        {
            if (_unloadedAmount >= _requiredAmount)
            {
                Debug.Log($"Unload complete: {_lootType} x{_requiredAmount}");
            }
        }
    }
}