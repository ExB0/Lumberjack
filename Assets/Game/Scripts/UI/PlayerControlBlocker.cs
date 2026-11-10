using Controller;
using UnityEngine;

namespace UI
{
    public class PlayerControlBlocker : MonoBehaviour
    {
        [SerializeField] private Mover _mover;

        private void OnEnable()
        {
            if (_mover != null)
            {
                _mover.SetMovementBlocked(true);
            }
        }

        private void OnDisable()
        {
            if (_mover != null)
            {
                _mover.SetMovementBlocked(false);
            }
        }
    }
}