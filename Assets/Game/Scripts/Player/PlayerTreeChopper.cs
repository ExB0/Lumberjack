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

        private readonly Collider[] _treeColliders = new Collider[10];

        private Animator _animator;
        private RigidbodyMove _movement;
        private TreeResource _currentTree;
        private bool _isChopping;

        public bool IsChopping => _isChopping;

        private void Awake()
        {
            _movement = GetComponent<RigidbodyMove>();

            _animator = _movement.Animator;

            if (_movement == null)
            {
                Debug.LogWarning("RigidbodyMove == null");
                return;
            }

            if (_animator == null)
            {
                Debug.LogWarning("Animator == null");
                return;
            }
        }

        private void Update()
        {
            FindCurrentTree();

            if (_currentTree == null || _currentTree.IsDestroyed)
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

        private void FindCurrentTree()
        {
            if (_currentTree != null && !_currentTree.IsDestroyed)
            {
                float distanceToCurrentTree = Vector3.Distance(
                    transform.position,
                    _currentTree.transform.position);

                if (distanceToCurrentTree <= _chopRadius)
                    return;
            }

            _currentTree = null;

            int count = Physics.OverlapSphereNonAlloc(
                transform.position,
                _chopRadius,
                _treeColliders,
                _treeLayerMask,
                QueryTriggerInteraction.Collide);

            float closestDistanceSqr = float.MaxValue;
            TreeResource closestTree = null;

            for (int i = 0; i < count; i++)
            {
                Collider treeCollider = _treeColliders[i];

                if (treeCollider == null)
                    continue;

                TreeResource tree = treeCollider.GetComponentInParent<TreeResource>();

                if (tree == null)
                    continue;

                if (tree.IsDestroyed)
                    continue;

                float distanceSqr = (tree.transform.position - transform.position).sqrMagnitude;

                if (distanceSqr < closestDistanceSqr)
                {
                    closestDistanceSqr = distanceSqr;
                    closestTree = tree;
                }
            }

            _currentTree = closestTree;
        }

        private void StartChopping()
        {
            if (_isChopping)
                return;

            _isChopping = true;

            if (_animator != null)
                _animator.SetBool("Chop", true);
        }

        private void StopChopping()
        {
            if (_isChopping == false)
                return;

            _isChopping = false;

            if (_animator != null)
                _animator.SetBool("Chop", false);
        }

        public void AnimationHitTree()
        {
            if (_isChopping == false)
                return;

            HitCurrentTree();
        }

        private void HitCurrentTree()
        {
            if (_currentTree == null)
                return;

            if (_currentTree.IsDestroyed)
                return;

            _currentTree.TakeDamage(_damagePerHit);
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