using System;
using UnityEngine;
using GameManagers;
using Loot;

namespace GameResources
{
    [RequireComponent(typeof(IResourceVisual), typeof(Outline))]
    public class Resource : MonoBehaviour
    {
        private const int MinimumHealth = 1;
        private const int MinimumLootAmount = 0;

        [SerializeField] private ResourceConfig _config;
        [SerializeField] private LootFactory _lootFactory;

        private int _health;
        private bool _isDestroyed;
        private IResourceVisual _visual;
        private MonoBehaviour _reservedBy;
        private ResourceLootBatch _lootBatch;
        private Outline _outline;
        private Vector3 _startLocalPosition;
        private Quaternion _startLocalRotation;
        private Vector3 _startLocalScale;

        public event Action<Resource> Unavailable;

        public ResourceConfig Config => 
            _config;

        public LootType LootType => 
            _config != null ? _config.LootType : default;

        public bool IsDestroyed => 
            _isDestroyed;

        public bool IsAvailable => 
            isActiveAndEnabled && _config != null && !_isDestroyed;

        public ResourceLootBatch LootBatch => 
            _lootBatch ??= new ResourceLootBatch();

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
            _startLocalPosition = transform.localPosition;
            _startLocalRotation = transform.localRotation;
            _startLocalScale = transform.localScale;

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

        private void OnDisable()
        {
            _reservedBy = null;

            _lootBatch?.Close();

            Unavailable?.Invoke(this);
        }

        private void OnEnable()
        {
            if (!_isDestroyed && _lootBatch != null && _lootBatch.IsClosed)
            {
                _lootBatch = null;
            }
        }

        public void SetRuntimeDependencies(
            LootFactory lootFactory)
        {
            _lootFactory = lootFactory;
        }

        internal void ResetForRespawn()
        {
            _health = Mathf.Max(MinimumHealth, _config.MaxHealth);
            _isDestroyed = false;
            _reservedBy = null;
            _lootBatch = null;

            transform.SetLocalPositionAndRotation(_startLocalPosition, _startLocalRotation);
            transform.localScale = _startLocalScale;

            _visual?.ResetToStart();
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
            if (GetComponentInParent<ResourceRespawnPoint>() != null)
            {
                gameObject.SetActive(false);
                return;
            }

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
