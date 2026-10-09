using Controller;
using GameResources;
using UnityEngine;

namespace Player
{
    [RequireComponent(typeof(Mover))]
    public class Harvester : MonoBehaviour
    {
        private const float RayHeight = 0.5f;

        private static readonly int HarvestParameter =
            Animator.StringToHash("Harvest");

        [Header("Detection")]
        [SerializeField, Min(0.1f)] private float _detectRange = 2f;
        [SerializeField] private LayerMask _resourceLayerMask;

        [Header("Harvest")]
        [SerializeField, Min(1)] private int _damagePerHit = 1;

        private Animator _animator;
        private Mover _mover;
        private Resource _currentResource;
        private bool _isHarvesting;

        private void Awake()
        {
            _mover = GetComponent<Mover>();
            _animator = GetComponentInChildren<Animator>();

            if (_mover == null)
            {
                Debug.LogError(
                    "Harvester: Mover is missing.",
                    this);

                enabled = false;
                return;
            }

            if (_animator == null)
            {
                Debug.LogError(
                    "Harvester: Animator is missing.",
                    this);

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

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawRay(
                GetRayOrigin(),
                transform.forward * _detectRange);
        }
#endif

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

            _currentResource.TakeDamage(
                _damagePerHit);
        }

        private void StartHarvesting(Resource resource)
        {
            if (resource == null)
            {
                return;
            }
            resource.ShowOutline();
            _currentResource = resource;
            _isHarvesting = true;

            _animator.SetBool(
                HarvestParameter,
                true);
        }

        private void StopHarvesting()
        {
            _isHarvesting = false;

            if (_currentResource != null)
            {
                _currentResource.HideOutline();
            }
            
            _currentResource = null;

            if (_animator != null)
            {
                _animator.SetBool(
                    HarvestParameter,
                    false);
            }
        }

        private bool IsCurrentResourceValid()
        {
            if (_currentResource == null ||
                !_currentResource.IsAvailable)
            {
                return false;
            }

            if (!TryGetResourceInFront(
                    out Resource resource))
            {
                return false;
            }

            return resource == _currentResource;
        }

        private bool TryGetResourceInFront(
            out Resource resource)
        {
            resource = null;

            bool hasHit = Physics.Raycast(
                GetRayOrigin(),
                transform.forward,
                out RaycastHit hit,
                _detectRange,
                _resourceLayerMask,
                QueryTriggerInteraction.Collide);

            if (!hasHit)
            {
                return false;
            }

            if (!hit.collider.TryGetComponent(
                    out resource))
            {
                return false;
            }

            return resource.IsAvailable;
        }

        private Vector3 GetRayOrigin()
        {
            return transform.position +
                   Vector3.up * RayHeight;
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