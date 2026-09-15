using Controller;
using Trees;
using UnityEngine;

namespace Player
{
    [RequireComponent(typeof(Mover))]
    public class Harvester : MonoBehaviour
    {
        private const string Harvest = nameof(Harvest);
        private const float RayHeight = 1;

        [Header("Detection")]
        [SerializeField] private float _detectRange = 2f;
        [SerializeField] private LayerMask _resourceLayerMask;

        [Header("Chop Settings")]
        [SerializeField] private int _damagePerHit = 1;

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
                Debug.LogWarning("Mover или Animator отсутствуют");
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
            if (_isGathering)
            {
                if (IsTargetStillValid() == false)
                    Stop();
                return;
            }

            FindCurrentResource();

            if (_currentResource == null)
                return;

            Begin();
        }

        private bool IsTargetStillValid()
        {
            if (_currentResource == null)
                return false;

            return TryGetResourceInFront(out Resource resource) && resource == _currentResource;
        }

        private void FindCurrentResource()
        {
            _currentResource = TryGetResourceInFront(out Resource resource) ? resource : null;
        }

        private bool TryGetResourceInFront(out Resource resource)
        {
            resource = null;

            if (Physics.Raycast(GetPointOriginRay(), transform.forward, out RaycastHit hit,
                    _detectRange, _resourceLayerMask, QueryTriggerInteraction.Collide) == false)
                return false;

            return hit.collider.TryGetComponent(out resource);
        }

        private Vector3 GetPointOriginRay()
        {
            return transform.position + Vector3.up * RayHeight;
        }

        private void OnMovingChanged(bool isMoving)
        {
            if (isMoving)
                Stop();
        }

        private void Begin()
        {
            _isGathering = true;
            _animator.SetBool(Harvest, true);
        }

        private void Stop()
        {
            if (_isGathering == false)
                return;

            _isGathering = false;
            _animator.SetBool(Harvest, false);
        }

        public void AnimationHit()
        {
            if (_isGathering == false)
                return;

            HitCurrentResource();
        }

        private void HitCurrentResource()
        {
            if (_currentResource == null)
                return;

            _currentResource.TakeDamage(_damagePerHit);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;

            Vector3 origin = transform.position + Vector3.up * RayHeight;

            Gizmos.DrawRay(
                origin,
                transform.forward * _detectRange
            );
        }
#endif
    }
}