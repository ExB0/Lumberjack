using Controller;
using GameResources;
using UnityEngine;

namespace Player
{
    [RequireComponent(typeof(Mover))]
    public class Harvester : MonoBehaviour
    {
        private const string Harvest = nameof(Harvest);
        private const float RayHeight = 1f;

        [Header("Detection")]
        [SerializeField]
        private float _detectRange = 2f;
        [SerializeField]
        private LayerMask _resourceLayerMask;

        [Header("Chop Settings")]
        [SerializeField]
        private int _damagePerHit = 1;

        private Animator _animator;
        private Mover _movement;
        private Resource _currentResource;
        private bool _isGathering;

        private void Awake()
        {
            _movement = GetComponent<Mover>();
            _animator = GetComponentInChildren<Animator>();

            if (_movement == null || _animator == null)
            {
                Debug.LogError("Harvester: Mover or Animator is missing.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_movement != null)
                _movement.MovingChanged += OnMovingChanged;
        }

        private void OnDisable()
        {
            if (_movement != null)
                _movement.MovingChanged -= OnMovingChanged;

            Stop();
        }

        private void Update()
        {
            if (_movement.IsMoving)
            {
                Stop();
                return;
            }

            if (_isGathering)
            {
                if (!IsTargetStillValid())
                    Stop();

                return;
            }

            if (TryGetResourceInFront(out Resource resource))
            {
                _currentResource = resource;
                _isGathering = true;
                _animator.SetBool(Harvest, true);
            }
        }

        public void AnimationHit()
        {
            if (!_isGathering || _movement.IsMoving)
                return;

            if (!IsTargetStillValid())
            {
                Stop();
                return;
            }

            _currentResource.TakeDamage(_damagePerHit);
        }

        private bool IsTargetStillValid()
        {
            return _currentResource != null && _currentResource.IsAvailable &&
                   TryGetResourceInFront(out Resource resource) && resource == _currentResource;
        }

        private bool TryGetResourceInFront(out Resource resource)
        {
            resource = null;

            if (!Physics.Raycast(GetRayOrigin(), transform.forward, out RaycastHit hit,
                                 _detectRange, _resourceLayerMask, QueryTriggerInteraction.Collide))
            {
                return false;
            }

            return hit.collider.TryGetComponent(out resource) && resource.IsAvailable;
        }

        private Vector3 GetRayOrigin()
        {
            return transform.position + Vector3.up * RayHeight;
        }

        private void OnMovingChanged(bool isMoving)
        {
            if (isMoving)
                Stop();
        }

        private void Stop()
        {
            _isGathering = false;
            _currentResource = null;

            if (_animator != null)
                _animator.SetBool(Harvest, false);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(GetRayOrigin(), transform.forward * _detectRange);
        }
#endif
    }
}
