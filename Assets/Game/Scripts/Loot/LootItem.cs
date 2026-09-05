using Player;
using UnityEngine;

namespace Loot
{
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(CollectionAnimator))]
    public class LootItem : MonoBehaviour
    {
        [Header("Loot")]
        [SerializeField] private LootType _lootType;
        [SerializeField] private int _amount = 1;

        private Collider _collider;
        private CollectionAnimator _collectionAnimator;

        private bool _isCollecting;

        public LootType LootType => _lootType;

        public int Amount => _amount;

        public bool IsCollecting => _isCollecting;

        public float Height =>
            _collider != null
                ? _collider.bounds.size.y
                : 1f;

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _collectionAnimator = GetComponent<CollectionAnimator>();
        }

        public void Init(LootType lootType, int amount)
        {
            _lootType = lootType;
            _amount = amount;
        }

        public void Collect(Collector collector)
        {
            if (_isCollecting)
                return;

            _isCollecting = true;

            Debug.Log($"Collected {_lootType}: {_amount}");

            collector.BackpackStacks.GetOrCreateStack(_lootType);
        }

        public void CollectWithAnimation(Transform targetParent, Vector3 finalLocalPosition, float jumpHeight, float duration, System.Action onComplete = null)
        {
            if (_isCollecting)
                return;

            _isCollecting = true;

            if (_collider != null)
                _collider.enabled = false;

            _collectionAnimator.CollectWithAnimation(targetParent, finalLocalPosition, jumpHeight, duration, () =>
             {
                 _isCollecting = false;

                 onComplete?.Invoke();
             });
        }
    }
}