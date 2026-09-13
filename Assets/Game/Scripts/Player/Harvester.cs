using Controller;
using Trees;
using UnityEngine;

namespace Player
{
    [RequireComponent(typeof(RigidbodyMove))]
    public class Harvester : MonoBehaviour
    {
        private const float RayHeight = 1.5f;


        [Header("Detection")]
        [SerializeField] private float _detectRange = 2f;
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

            if (_movement.IsMoving)
            {
                StopHarvesting();
                return;
            }

            BeginHarvesting();
        }

        private void FindCurrentResource()
        {
            if (Physics.Raycast(GetPointOriginRay(), transform.forward, out RaycastHit hit, _detectRange, _resourceLayerMask, QueryTriggerInteraction.Collide))
            {
                Resource resource = hit.collider.GetComponentInParent<Resource>();

                if (resource != null && !resource.IsDestroyed)
                {
                    _currentResource = resource;
                    return;
                }
            }

            _currentResource = null;
        }

        private Vector3 GetPointOriginRay()
        {
            return transform.position + Vector3.up * RayHeight;
        }

        private void BeginHarvesting()
        {
            if (_isHarvesting)
                return;

            _isHarvesting = true;
            _animator.SetBool("Harvest", true);
        }

        private void StopHarvesting()
        {
            if (_isHarvesting == false)
                return;

            _isHarvesting = false;
            _animator.SetBool("Harvest", false);
        }

        public void AnimationHit()
        {
            if (_isHarvesting == false)
                return;

            HitCurrentResource();
        }

        private void HitCurrentResource()
        {
            if (_currentResource == null || _currentResource.IsDestroyed)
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