using Loot;

using UnityEngine;

using GameManagers;

namespace Trees
{
    public class Resource : MonoBehaviour
    {
        [SerializeField] private ResourceConfig _config;
        [SerializeField] private LootFactory _lootFactory;

        private int _health;
        private bool _isDestroyed;
        private IResourceVisual _visual;

        public bool IsDestroyed => _isDestroyed;

        private void Awake()
        {
            _visual = GetComponent<IResourceVisual>();

            if (_visual == null)
                Debug.LogError($"Resource {name} missing IResourceVisual");

            if (_config == null)
                Debug.LogError($"Resource {name} missing config");

            _health = _config.MaxHealth;
        }

        public void TakeDamage(int damage)
        {
            if (_isDestroyed) 
                return;

            _health -= damage;

            _visual?.PlayHit();
            
            if (SoundManager.Instance != null)
                SoundManager.Instance.PlayHitSound(_config.HitSound);

            if (_config.LootOnEachHit)
                SpawnLoot(_config.LootPerHit);

            if (_health <= 0)
                DestroyResource();
        }

        private void DestroyResource()
        {
            if (_isDestroyed) 
                return;

            _isDestroyed = true;

            if (_config.LootOnDestroy)
            {
                SpawnLoot(GetRandomLoot());
            }

            if (_config.DestroyWithAnimation && _visual != null)
            {
                _visual.PlayDestroy(() => 
                Destroy(gameObject));
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private int GetRandomLoot()
        {
            return Random.Range(_config.DestroyLootMin, _config.DestroyLootMax + 1);
        }

        private void SpawnLoot(int count)
        {
            if (_lootFactory == null || count <= 0) 
                return;

            _lootFactory.SpawnManyAround(
                _config.LootType,
                transform.position,
                count,
                _config.AmountPerLoot,
                _config.DropRadius,
                _config.DropHeight);
        }
    }
}