using Controller;
using Trees;
using UnityEngine;

namespace Player
{
    [RequireComponent(typeof(RigidbodyMove))]
    public class Harvester : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField] private float _detectRange = 2f;
        [SerializeField] private float _detectRadius = 0.2f;
        [SerializeField] private LayerMask _resourceLayerMask;

        [Header("Chop Settings")]
        [SerializeField] private int _damagePerHit = 1;

        private Animator _animator;
        private RigidbodyMove _movement;
        private Resource _currentResource;
        private bool _isHarvesting;

        public bool IsHarvesting => _isHarvesting;

        private void Awake()
        {
            _movement = GetComponent<RigidbodyMove>();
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

            if (_currentResource == null || _currentResource.IsDestroyed)
            {
                StopHarvesting();
                return;
            }

            if (_movement != null && _movement.IsMoving)
            {
                StopHarvesting();
                return;
            }

            BeginHarvesting();
        }

        private void FindCurrentResource()
        {
            if (_currentResource != null && !_currentResource.IsDestroyed && IsInFront(_currentResource.transform))
                return;

            _currentResource = null;

            Vector3 origin = transform.position + Vector3.up * 0.5f;
            Ray ray = new Ray(origin, transform.forward);

            if (Physics.SphereCast(ray, _detectRadius, out RaycastHit hit, _detectRange, _resourceLayerMask, QueryTriggerInteraction.Collide))
            {
                Resource resource = hit.collider.GetComponentInParent<Resource>();
                if (resource != null && !resource.IsDestroyed)
                    _currentResource = resource;
            }
        }
        
        private bool IsInFront(Transform target)
        {
            Vector3 toTarget = target.position - transform.position;
            if (toTarget.magnitude > _detectRange)
                return false;

            return Vector3.Dot(transform.forward, toTarget.normalized) > 0.5f;
        }

        private void BeginHarvesting()
        {
            if (_isHarvesting) 
                return;

            _isHarvesting = true;
            if (_animator != null)
                _animator.SetBool("Harvest", true);
        }

        private void StopHarvesting()
        {
            if (!_isHarvesting) return;
            _isHarvesting = false;
            if (_animator != null)
                _animator.SetBool("Harvest", false);
        }

        public void AnimationHit()
        {
            if (!_isHarvesting) return;
            HitCurrentResource();
        }

        private void HitCurrentResource()
        {
            if (_currentResource == null || _currentResource.IsDestroyed) return;
            _currentResource.TakeDamage(_damagePerHit);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Vector3 origin = transform.position + Vector3.up * 0.7f;
            Gizmos.DrawRay(origin, transform.forward * _detectRange);
            Gizmos.DrawWireSphere(origin + transform.forward * _detectRange, _detectRadius);
        }
#endif
    }
}