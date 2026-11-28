using UnityEngine;

namespace Helper
{
    public sealed class HelperAnimationRelay : MonoBehaviour
    {
        [SerializeField]
        private Helper _helper;

        private void Awake()
        {
            if (_helper == null)
            {
                _helper = GetComponentInParent<Helper>();
            }
        }

        public void AnimationHit()
        {
            if (_helper != null)
            {
                _helper.AnimationHit();
            }
        }
    }
}
