using Loot;
using UnityEngine;

namespace Trees
{
    [RequireComponent(typeof(TreeVisual))]
    public class TreeResource : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField] private int _maxHealth = 3;

        [Header("Loot")]
        [SerializeField] private LootType _lootType = LootType.Wood;
        [SerializeField] private int _minLootCount = 2;
        [SerializeField] private int _maxLootCount = 5;
        [SerializeField] private int _amountPerLoot = 1;
        [SerializeField] private float _dropRadius = 1.5f;
        [SerializeField] private float _dropHeight = 0.2f;
        [SerializeField] private LootFactory _lootFactory;

        private int _health;
        private bool _isDestroyed;
        private TreeVisual _visual;

        public bool IsDestroyed => _isDestroyed;

        private void Awake()
        {
            _visual = GetComponent<TreeVisual>();
            _health = _maxHealth;
        }

        public void TakeDamage(int damage)
        {
            if (_isDestroyed)
                return;

            _health -= damage;

            if (_visual != null)
                _visual.PlayHitShake();

            if (_health <= 0)
            {
                DestroyTree();
            }
        }

        private void DestroyTree()
        {
            if (_isDestroyed)
                return;

            _isDestroyed = true;

            SpawnLoot();

            if (_visual != null)
            {
                _visual.PlayFall(() =>
                {
                    Destroy(gameObject);
                });
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void SpawnLoot()
        {
            if (_lootFactory == null)
            {
                Debug.LogWarning("LootFactory instance not found in scene.");
                return;
            }

            int lootCount = Random.Range(_minLootCount, _maxLootCount + 1);

            _lootFactory.SpawnManyAround(
                _lootType,
                transform.position,
                lootCount,
                _amountPerLoot,
                _dropRadius,
                _dropHeight
            );
        }
    }
}