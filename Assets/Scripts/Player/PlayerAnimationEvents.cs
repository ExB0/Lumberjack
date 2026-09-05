using UnityEngine;

namespace Player
{
    public class PlayerAnimationEvents : MonoBehaviour
    {
        [SerializeField] private PlayerTreeChopper _treeChopper;

        public void AnimationHitTree()
        {
            if (_treeChopper != null)
                _treeChopper.AnimationHitTree();
        }
    }
}
