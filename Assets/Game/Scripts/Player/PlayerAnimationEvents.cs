using UnityEngine;

namespace Player
{
    public class PlayerAnimationEvents : MonoBehaviour
    {
        [SerializeField] private Harvester _harvester;

        public void AnimationHit()
        {
            if (_harvester != null)
                _harvester.AnimationHit();
        }
    }
}