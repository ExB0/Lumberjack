using System;
using GameManagers;
using Loot;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace GameResources
{
    [MovedFrom("Trees")]
    public class Resource : MonoBehaviour
    {
        [SerializeField]
        private ResourceConfig _config;
        [SerializeField]
        private LootFactory _lootFactory;
        [SerializeField]
        private Transform _interactionPoint;

        private int _health;
        private bool _isDestroyed;
        private IResourceVisual _visual;
        private ResourceRegistry _registry;
        private MonoBehaviour _reservedBy;
        private ResourceLootBatch _lootBatch;

        public event Action<Resource> Unavailable;

        public ResourceConfig Config => _config;

        public LootType LootType => _config != null ? _config.LootType : default;

        public bool IsDestroyed => _isDestroyed;

        public bool IsAvailable => isActiveAndEnabled && _config != null && !_isDestroyed;

        public Transform InteractionPoint =>
            _interactionPoint != null ? _interactionPoint : transform;

        public ResourceLootBatch LootBatch => _lootBatch ??= new ResourceLootBatch();

        private void Awake()
        {
            _visual = GetComponent<IResourceVisual>();

            if (_visual == null)
                Debug.LogWarning($"Resource {name}: missing visual.", this);

            if (_config == null)
            {
                Debug.LogError($"Resource {name}: missing config.", this);
                enabled = false;
                return;
            }

            _health = Mathf.Max(1, _config.MaxHealth);
        }

        private void OnEnable()
        {
            if (!_isDestroyed && _lootBatch != null && _lootBatch.IsClosed)
                _lootBatch = null;

            if (_registry != null && IsAvailable)
                _registry.Register(this);
        }

        private void OnDisable()
        {
            _reservedBy = null;
            _lootBatch?.Close();

            if (_registry != null)
                _registry.Unregister(this);

            Unavailable?.Invoke(this);
        }

        public void SetRuntimeDependencies(LootFactory lootFactory, ResourceRegistry registry,
                                           Transform interactionPoint = null)
        {
            _lootFactory = lootFactory;

            if (interactionPoint != null)
                _interactionPoint = interactionPoint;

            BindRegistry(registry);
        }

        public void BindRegistry(ResourceRegistry registry)
        {
            if (_registry == registry)
                return;

            if (_registry != null)
                _registry.Unregister(this);

            _registry = registry;

            if (_registry != null && IsAvailable)
                _registry.Register(this);
        }

        public bool CanReserve(MonoBehaviour owner)
        {
            return owner != null && owner.isActiveAndEnabled && IsAvailable &&
                   (_reservedBy == null || _reservedBy == owner);
        }

        public bool TryReserve(MonoBehaviour owner)
        {
            if (!CanReserve(owner))
                return false;

            _reservedBy = owner;
            return true;
        }

        public void ReleaseReservation(MonoBehaviour owner)
        {
            if (_reservedBy == owner)
                _reservedBy = null;
        }

        public void TakeDamage(int damage)
        {
            if (!IsAvailable || damage <= 0)
                return;

            _health = damage >= _health ? 0 : _health - damage;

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
            _reservedBy = null;

            if (_registry != null)
                _registry.Unregister(this);

            if (_config.LootOnDestroy)
                SpawnLoot(GetRandomLoot());

            LootBatch.Close();
            Unavailable?.Invoke(this);

            if (_config.DestroyWithAnimation && _visual != null)
                _visual.PlayDestroy(DestroyObject);
            else
                DestroyObject();
        }

        private void DestroyObject()
        {
            if (this != null)
                Destroy(gameObject);
        }

        private int GetRandomLoot()
        {
            int minimum = Mathf.Max(0, _config.DestroyLootMin);
            int maximum = Mathf.Max(minimum, _config.DestroyLootMax);
            maximum = Mathf.Min(maximum, int.MaxValue - 1);
            minimum = Mathf.Min(minimum, maximum);
            return UnityEngine.Random.Range(minimum, maximum + 1);
        }

        private void SpawnLoot(int count)
        {
            if (_lootFactory == null || count <= 0)
                return;

            _lootFactory.SpawnManyAround(_config.LootType, transform.position, count,
                                         _config.AmountPerLoot, _config.DropRadius,
                                         _config.DropHeight, LootBatch);
        }
    }
}
