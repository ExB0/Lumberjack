using Controller;
using GameResources;
using Loot;
using Player.Toolkit;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Player
{
    [RequireComponent(typeof(Mover))]
    public class Harvester : MonoBehaviour
    {
        private const float DirectionThresholdSquared = 0.0001f;
        private const float CancelDelaySeconds = 0.05f;
        private readonly WaitForSeconds _cancelDelay = new WaitForSeconds(CancelDelaySeconds);
        private const float RayHeight = 0.5f;

        private static readonly int s_harvestParameter =
            Animator.StringToHash("Harvest");

        private static readonly int s_isPickaxeParameter =
            Animator.StringToHash("IsPickaxe");

        [Header("Detection")]
        [SerializeField, Min(0.1f)] private float _detectRange = 2f;

        [SerializeField, Range(1f, 120f)] private float _detectHalfAngle = 60f;

        [SerializeField] private LayerMask _resourceLayerMask;

        [Header("Harvest")]
        [SerializeField, Min(1)] private int _damagePerHit = 1;

        [SerializeField] private bool _logHarvestIssues = true;

        [SerializeField, Min(0.01f)] private float _hitWindowDuration = 0.15f;

        [Header("Axe Unlock")]
        [Tooltip("Нужно ли подобрать топор, чтобы рубить?")]
        [SerializeField] private bool _requiresAxe = true;

        [SerializeField] private string _axeRequiredSceneName = "Level01";

        private bool _hasAxe = false;
        private Animator _animator;
        private Mover _mover;
        private ResourceToolSelector _toolSelector;
        private Resource _currentResource;
        private Coroutine _hitWindowCoroutine;
        private Coroutine _cancelAfterHitCoroutine;
        private bool _isHarvesting;
        private bool _isHitWindowOpen;
        private bool _hasHitThisWindow;
        private WaitForSeconds _hitWindowDurationWait;

        private void Awake()
        {
            _hitWindowDurationWait = new WaitForSeconds(_hitWindowDuration);

            _mover = GetComponent<Mover>();
            _animator = GetComponentInChildren<Animator>();
            _toolSelector = GetComponentInChildren<ResourceToolSelector>(true);

            bool axeRequiredHere =
                _requiresAxe &&
                SceneManager.GetActiveScene().name == _axeRequiredSceneName;

            if (!axeRequiredHere)
            {
                _hasAxe = true;
            }

            if (_mover == null)
            {
                Debug.LogError("Harvester: Mover is missing.", this);
                enabled = false;
                return;
            }

            if (_animator == null)
            {
                Debug.LogError("Harvester: Animator is missing.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_mover != null)
            {
                _mover.MovingChanged += OnMovingChanged;
            }
        }

        private void OnDisable()
        {
            if (_mover != null)
            {
                _mover.MovingChanged -= OnMovingChanged;
            }

            StopHarvesting();
        }

        private void Update()
        {
            if (!_hasAxe)
            {
                return;
            }

            if (_mover.IsMoving)
            {
                StopHarvesting();
                return;
            }

            if (_isHarvesting)
            {
                if (!IsCurrentResourceValid())
                {
                    StopHarvesting();
                }

                return;
            }

            if (!TryGetResourceInFront(out Resource resource))
            {
                return;
            }

            StartHarvesting(resource);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawRay(
                GetRayOrigin(),
                transform.forward * _detectRange);
        }

        public void EquipAxe()
        {
            if (_hasAxe)
            {
                return;
            }

            _toolSelector.ShowFor(LootType.Wood);

            _hasAxe = true;
        }

        public void AnimationHit()
        {
            if (!_isHarvesting || _mover.IsMoving)
            {
                return;
            }

            if (!IsCurrentResourceValid())
            {
                StopHarvesting();
                return;
            }

            CloseHitWindow();
            if (_toolSelector == null || !_toolSelector.SetHitWindow(true))
            {
                LogHarvestIssue("Could not open tool hit window: selected tool or its hitbox is missing.", this);
                return;
            }

            _isHitWindowOpen = true;
            _hasHitThisWindow = false;
            _hitWindowCoroutine = StartCoroutine(CloseHitWindowAfterDelay());
        }

        public void HitAndCancel()
        {
            if (!_isHarvesting)
            {
                return;
            }

            AnimationHit();
            if (_cancelAfterHitCoroutine != null)
            {
                StopCoroutine(_cancelAfterHitCoroutine);
            }

            _cancelAfterHitCoroutine = StartCoroutine(CancelAfterOneFrame());
        }

        public void TryApplyToolDamage(ToolDamageHitbox hitbox, Resource resource)
        {
            if (!_isHarvesting ||
                !_isHitWindowOpen ||
                _hasHitThisWindow ||
                _mover == null ||
                _mover.IsMoving ||
                hitbox == null ||
                _toolSelector == null ||
                !_toolSelector.IsSelected(hitbox) ||
                resource == null ||
                resource != _currentResource ||
                !resource.IsAvailable)
            {
                return;
            }

            _hasHitThisWindow = true;
            resource.TakeDamage(_damagePerHit);
        }

        public void CancelHarvest()
        {
            if (!_isHarvesting && _currentResource == null)
            {
                return;
            }

            StopHarvesting();

            if (_animator != null)
            {
                _animator.SetFloat("Speed", 0f);
                _animator.Play("Locomotion", 0, 0f);
            }
        }

        private IEnumerator CancelAfterOneFrame()
        {
            yield return _cancelDelay;

            if (_animator != null)
            {
                _animator.SetFloat("Speed", 0f);
                _animator.Play("Locomotion", 0, 0f);
            }

            StopHarvesting();

            _cancelAfterHitCoroutine = null;
        }

        private void StartHarvesting(Resource resource)
        {
            if (!ValidateHarvestStart(resource))
            {
                return;
            }

            FaceResource(resource);

            resource.ShowOutline();
            _currentResource = resource;
            _isHarvesting = true;

            if (_toolSelector != null && !_toolSelector.ShowFor(resource.LootType))
            {
                LogHarvestIssue($"No tool configured for {resource.LootType}; harvesting will continue without showing a tool.", resource);
            }

            if (resource.LootType is LootType.Wood or LootType.Bamboo or LootType.Birch or LootType.Palm or LootType.Spruce)
            {
                _animator.SetBool(s_harvestParameter, true);
            }

            if (resource.LootType is LootType.Stone or LootType.Iron or LootType.Amber or LootType.Crystal or LootType.Gold)
            {
                _animator.SetBool(s_isPickaxeParameter, true);
            }
        }

        private void FaceResource(Resource resource)
        {
            if (_mover == null || resource == null)
            {
                return;
            }

            Vector3 direction = resource.transform.position - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude < DirectionThresholdSquared)
            {
                return;
            }

            _mover.FaceDirection(direction);
        }

        private bool ValidateHarvestStart(Resource resource)
        {
            if (resource == null)
            {
                LogHarvestIssue("Could not start harvesting: resource reference is null.", this);
                return false;
            }

            if (!resource.IsAvailable)
            {
                LogHarvestIssue("Could not start harvesting: resource is unavailable.", resource);
                return false;
            }

            return true;
        }

        private void StopHarvesting()
        {
            if (!_isHarvesting && _currentResource == null)
            {
                return;
            }

            CloseHitWindow();
            _isHarvesting = false;

            if (_currentResource != null)
            {
                _currentResource.HideOutline();
            }

            if (_toolSelector != null)
            {
                _toolSelector.Hide();
            }

            _currentResource = null;

            if (_animator != null)
            {
                _animator.SetBool(s_harvestParameter, false);
                _animator.SetBool(s_isPickaxeParameter, false);
            }
        }

        private bool IsCurrentResourceValid()
        {
            if (_currentResource == null || !_currentResource.IsAvailable)
            {
                return false;
            }

            if (!TryGetResourceInFront(out Resource resource))
            {
                return false;
            }

            return resource == _currentResource;
        }

        private bool TryGetResourceInFront(out Resource resource)
        {
            resource = null;

            Vector3 origin = GetRayOrigin();
            Vector3 forward = transform.forward;
            forward.y = 0f;

            if (forward.sqrMagnitude < DirectionThresholdSquared)
            {
                return false;
            }

            forward.Normalize();

            float minDot = Mathf.Cos(_detectHalfAngle * Mathf.Deg2Rad);
            float bestDot = minDot;
            Resource best = null;

            Collider[] hits = Physics.OverlapSphere(
                origin,
                _detectRange,
                _resourceLayerMask,
                QueryTriggerInteraction.Collide);

            foreach (Collider hit in hits)
            {
                Resource candidate = hit.GetComponentInParent<Resource>();

                if (candidate == null || !candidate.IsAvailable)
                {
                    continue;
                }

                Vector3 toResource = candidate.transform.position - origin;
                toResource.y = 0f;

                if (toResource.sqrMagnitude < DirectionThresholdSquared)
                {
                    continue;
                }

                float dot = Vector3.Dot(forward, toResource.normalized);

                if (dot < bestDot)
                {
                    continue;
                }

                bestDot = dot;
                best = candidate;
            }

            resource = best;
            return resource != null;
        }

        private Vector3 GetRayOrigin()
        {
            return transform.position + Vector3.up * RayHeight;
        }

        private void LogHarvestIssue(string message, UnityEngine.Object context)
        {
            if (_logHarvestIssues)
            {
                Debug.LogWarning($"{nameof(Harvester)}: {message}", context);
            }
        }

        private IEnumerator CloseHitWindowAfterDelay()
        {
            yield return _hitWindowDurationWait;

            _hitWindowCoroutine = null;
            _isHitWindowOpen = false;
            if (_toolSelector != null)
            {
                _toolSelector.SetHitWindow(false);
            }
        }

        private void CloseHitWindow()
        {
            if (_hitWindowCoroutine != null)
            {
                StopCoroutine(_hitWindowCoroutine);
                _hitWindowCoroutine = null;
            }

            _isHitWindowOpen = false;
            if (_toolSelector != null)
            {
                _toolSelector.SetHitWindow(false);
            }
        }

        private void OnMovingChanged(bool isMoving)
        {
            if (!isMoving)
            {
                return;
            }

            StopHarvesting();
        }
    }
}