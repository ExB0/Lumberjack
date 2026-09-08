using Controller;
using Trees;
using UnityEngine;

namespace Player
{
    [RequireComponent(typeof(RigidbodyMove))]
    public class PlayerTreeChopper : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField] private float _chopRadius = 2f;
        [SerializeField] private LayerMask _treeLayerMask;

        [Header("Chop Settings")]
        [SerializeField] private int _damagePerHit = 1;

        private readonly Collider[] _resourceColliders = new Collider[10];

        private Animator _animator;
        private RigidbodyMove _movement;
        private Resource _currentResource;
        private bool _isChopping;

        public bool IsChopping => _isChopping;

        private void Awake()
        {
            _movement = GetComponent<RigidbodyMove>();
            _animator = _movement.Animator;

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
                StopChopping();
                return;
            }

            if (_movement != null && _movement.IsMoving)
            {
                StopChopping();
                return;
            }

            StartChopping();
        }

        private void FindCurrentResource() 
        {
            if (_currentResource != null && !_currentResource.IsDestroyed)
            {
                float distance = Vector3.Distance(transform.position, _currentResource.transform.position);
                if (distance <= _chopRadius)
                    return;
            }

            _currentResource = null;

            int count = Physics.OverlapSphereNonAlloc(
                transform.position,
                _chopRadius,
                _resourceColliders,
                _treeLayerMask,
                QueryTriggerInteraction.Collide);

            float closestDistanceSqr = float.MaxValue;
            Resource closestResource = null;

            for (int i = 0; i < count; i++)
            {
                Collider col = _resourceColliders[i];
                if (col == null) continue;

                Resource resource = col.GetComponentInParent<Resource>();
                if (resource == null || resource.IsDestroyed) continue;

                float distanceSqr = (resource.transform.position - transform.position).sqrMagnitude;
                if (distanceSqr < closestDistanceSqr)
                {
                    closestDistanceSqr = distanceSqr;
                    closestResource = resource;
                }
            }

            _currentResource = closestResource;
        }

        private void StartChopping()
        {
            if (_isChopping) return;
            _isChopping = true;
            if (_animator != null)
                _animator.SetBool("Chop", true);
        }

        private void StopChopping()
        {
            if (!_isChopping) return;
            _isChopping = false;
            if (_animator != null)
                _animator.SetBool("Chop", false);
        }

        public void AnimationHitTree()
        {
            if (!_isChopping) return;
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
            Gizmos.DrawWireSphere(transform.position, _chopRadius);
        }
#endif
    }
}