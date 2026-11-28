using UnityEngine;

namespace Helper
{
    public class FollowParent : MonoBehaviour
    {
        private Rigidbody _rb;
        private Transform _targetParent;

        private void Start()
        {
            _rb = GetComponent<Rigidbody>();
            _targetParent = transform.parent;
        }

        private void FixedUpdate()
        {
            if (_targetParent != null && _rb != null && !_rb.isKinematic)
            {
                _rb.MovePosition(_targetParent.position);
                _rb.MoveRotation(_targetParent.rotation);
            }
        }
    }
}
