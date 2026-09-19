using UnityEngine;
namespace Helpers
{
    public sealed class HelperAnimationEvents : MonoBehaviour
    {
        [SerializeField]
        private Helper _helper;
        public void AnimationHit()
        {
            if (_helper != null)
                _helper.AnimationHit();
        }
    }
}
