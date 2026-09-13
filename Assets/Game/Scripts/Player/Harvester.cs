using Controller;
using Trees;
using Unity.Burst.CompilerServices;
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
                Debug.LogWarning("RigidbodyMove или Animator отсутствуют");
                enabled = false;
            }
        }

        private void Update()
        {
            FindCurrentResource();

            if (CanGather() == false)
            {
                Stop();
                return;
            }

            Begin();
        }

        private bool CanGather()
        {
            return _currentResource != null && _movement.IsMoving == false;
        }

        private void FindCurrentResource()
        {
            if (_isGathering)
                return;

            if (Physics.Raycast(GetPointOriginRay(), transform.forward, out RaycastHit hit, _detectRange, _resourceLayerMask, QueryTriggerInteraction.Collide))
            {
                if (TryGetResource(hit, out Resource resource) == false)
                    return;

                _currentResource = resource;
                return;
            }

            _currentResource = null;
        }

        private bool TryGetResource(RaycastHit hit, out Resource resource)
        {
            return hit.collider.TryGetComponent(out resource);
        }

        private Vector3 GetPointOriginRay()
        {
            return transform.position + Vector3.up * RayHeight;
        }

        private void Begin()
        {
            if (_isGathering)
                return;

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