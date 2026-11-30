using UnityEngine;

namespace Audio
{
    [DisallowMultipleComponent]
    public sealed class FootstepSurface : MonoBehaviour
    {
        [SerializeField] private FootstepProfile _profile;

        public FootstepProfile Profile => 
            _profile;
    }
}