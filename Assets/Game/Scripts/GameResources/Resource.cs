using System;
using UnityEngine;
using GameManagers;
using Loot;
using DG.Tweening;

namespace GameResources
{
    [RequireComponent(typeof(IResourceVisual), typeof(Outline))]
    public class Resource : MonoBehaviour
    {
        private const int MinimumHealth = 1;
        private const int MinimumLootAmount = 0;

        [SerializeField] private ResourceConfig _config;
        [SerializeField] private LootFactory _lootFactory;

        [Header("Sink After Destruction")]
        [SerializeField, Min(0.01f)] private float _sinkDuration = 0.9f;
        [SerializeField, Min(0f)] private float _sinkPadding = 0.15f;

        private Renderer[] _renderers;
        private Tween _sinkTween;
        private float _sinkSurfaceY;

        public bool IsDestroyAnimationPlaying { get; private set; }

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

            _renderers = GetComponentsInChildren<Renderer>(true);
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
            _sinkTween?.Kill();
            _sinkTween = null;
            IsDestroyAnimationPlaying = false;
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
            _sinkTween?.Kill();
            _sinkTween = null;
            IsDestroyAnimationPlaying = false;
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

            //approach_building approach_resources light_bonfire take_axe build_tent
        }

        public void ShowOutline()
        {
            _outline.Show();
        }

        public void HideOutline()
        {
            _outline.Hide();
        }

        private void DestroyResource()
        {
            if (_isDestroyed)
            {
                return;
            }

            _isDestroyed = true;
            IsDestroyAnimationPlaying = _config.DestroyWithAnimation && _visual != null;
            _sinkSurfaceY = transform.position.y;
           
            foreach (Renderer renderer in _renderers)
            {
                if (IsVisibleMesh(renderer))
                    _sinkSurfaceY = Mathf.Min(_sinkSurfaceY, renderer.bounds.min.y);
            }
            HideOutline();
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
                _visual.PlayDestroy(BeginSink);
            }
            else
            {
                DestroyObject();
            }
        }

        private static bool IsVisibleMesh(Renderer renderer)
        {
            return renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy &&
                   (renderer is MeshRenderer || renderer is SkinnedMeshRenderer);
        }

        private void BeginSink()
        {
            // Fractured resources create their reusable chunk renderers on first destruction.
            _renderers = GetComponentsInChildren<Renderer>(true);
            float highestPoint = transform.position.y;
            // Measure after the fall, in world space, to handle rotated/scaled resource parents.
            foreach (Renderer renderer in _renderers)
            {
                if (IsVisibleMesh(renderer))
                    highestPoint = Mathf.Max(highestPoint, renderer.bounds.max.y);
            }

            float depth = Mathf.Max(0f, highestPoint - _sinkSurfaceY) + Mathf.Max(0f, _sinkPadding);
            _sinkTween = transform.DOMoveY(transform.position.y - depth, Mathf.Max(0.01f, _sinkDuration))
                .SetEase(Ease.InOutSine)
                .SetRecyclable(false)
                .OnComplete(DestroyObject);
        }

        private void DestroyObject()
        {
            _sinkTween = null;
            IsDestroyAnimationPlaying = false;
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
