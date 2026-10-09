using System;

using UnityEngine;

using GameManagers;
using Loot;

namespace GameResources
{
    public class Resource : MonoBehaviour
    {
        private const int MinimumHealth = 1;
        private const int MinimumLootAmount = 0;

        [SerializeField] private ResourceConfig _config;
        [SerializeField] private LootFactory _lootFactory;

        private int _health;
        private bool _isDestroyed;
        private IResourceVisual _visual;
        private ResourceRegistry _registry;
        private MonoBehaviour _reservedBy;
        private ResourceLootBatch _lootBatch;
        private Outline _outline;

        public event Action<Resource> Unavailable;

        public ResourceConfig Config => _config;
        public LootType LootType => _config != null ? _config.LootType : default;
        public bool IsDestroyed => _isDestroyed;
        public bool IsAvailable => isActiveAndEnabled && _config != null && !_isDestroyed;
        public ResourceLootBatch LootBatch => _lootBatch ??= new ResourceLootBatch();

        public Transform ExtractionPoint
        {
            get
            {
                ResourceRespawnPoint respawnPoint =
                    GetComponentInParent<ResourceRespawnPoint>();

                return respawnPoint != null
                    ? respawnPoint.GetExtractionPoint()
                    : null;
            }
        }

        private void Awake()
        {
            _visual = GetComponent<IResourceVisual>();
            _outline = GetComponent<Outline>();

            if (_outline == null)
            {
                Debug.LogWarning(
                    $"Resource {name}: Outline component is missing; resource highlighting is disabled.",
                    this);
            }
            
            if (_visual == null)
            {
                Debug.LogWarning(
                    $"Resource {name}: resource visual is missing.",
                    this);
            }

            if (_config == null)
            {
                Debug.LogError(
                    $"Resource {name}: ResourceConfig is missing.",
                    this);

                enabled = false;
                return;
            }

            _health = Mathf.Max(
                MinimumHealth,
                _config.MaxHealth);
        }

        private void OnEnable()
        {
            if (!_isDestroyed &&
                _lootBatch != null &&
                _lootBatch.IsClosed)
            {
                _lootBatch = null;
            }

            if (_registry != null && IsAvailable)
            {
                _registry.Register(this);
            }
        }

        private void OnDisable()
        {
            _reservedBy = null;

            _lootBatch?.Close();

            if (_registry != null)
            {
                _registry.Unregister(this);
            }

            Unavailable?.Invoke(this);
        }

        public void SetRuntimeDependencies(
            LootFactory lootFactory,
            ResourceRegistry registry)
        {
            _lootFactory = lootFactory;

            BindRegistry(registry);
        }

        public void BindRegistry(ResourceRegistry registry)
        {
            if (_registry == registry)
            {
                return;
            }

            if (_registry != null)
            {
                _registry.Unregister(this);
            }

            _registry = registry;

            if (_registry != null && IsAvailable)
            {
                _registry.Register(this);
            }
        }

        public bool CanReserve(MonoBehaviour owner)
        {
            return owner != null &&
                   owner.isActiveAndEnabled &&
                   IsAvailable &&
                   (_reservedBy == null || _reservedBy == owner);
        }

        public bool TryReserve(MonoBehaviour owner)
        {
            if (!CanReserve(owner))
            {
                return false;
            }

            _reservedBy = owner;

            return true;
        }

        public void ReleaseReservation(MonoBehaviour owner)
        {
            if (_reservedBy != owner)
            {
                return;
            }

            _reservedBy = null;
        }

        public void TakeDamage(int damage)
        {
            if (!IsAvailable || damage <= 0)
            {
                return;
            }

            _health = Mathf.Max(0,_health - damage);

            _visual?.PlayHit();

            PlayHitSound();

            if (_config.LootOnEachHit)
            {
                SpawnLoot(_config.LootPerHit);
            }

            if (_health <= 0)
            {
                DestroyResource();
            }
        }

        public void ShowOutline()
        {
            _outline?.Show();
        }

        public void HideOutline()
        {
            _outline?.Hide();
        }

        private void DestroyResource()
        {
            if (_isDestroyed)
            {
                return;
            }

            _isDestroyed = true;
            _reservedBy = null;

            if (_registry != null)
            {
                _registry.Unregister(this);
            }

            if (_config.LootOnDestroy)
            {
                int lootAmount = GetRandomLootAmount();

                SpawnLoot(lootAmount);
            }

            LootBatch.Close();

            Unavailable?.Invoke(this);

            if (_config.DestroyWithAnimation && _visual != null)
            {
                _visual.PlayDestroy(DestroyObject);
            }
            else
            {
                DestroyObject();
            }
        }

        private void DestroyObject()
        {
            Destroy(gameObject);
        }

        private int GetRandomLootAmount()
        {
            int minimumAmount = Mathf.Max(
                MinimumLootAmount,
                _config.DestroyLootMin);

            int maximumAmount = Mathf.Max(
                minimumAmount,
                _config.DestroyLootMax);

            return UnityEngine.Random.Range(
                minimumAmount,
                maximumAmount + 1);
        }

        private void SpawnLoot(int count)
        {
            if (_lootFactory == null || count <= 0)
            {
                return;
            }

            _lootFactory.SpawnManyAround(
                _config.LootType,
                transform.position,
                count,
                _config.AmountPerLoot,
                _config.DropRadius,
                _config.DropHeight,
                LootBatch);
        }

        private void PlayHitSound()
        {
            if (SoundManager.Instance == null)
            {
                return;
            }

            SoundManager.Instance.PlayHitSound(
                _config.HitSound);
        }
    }
}
