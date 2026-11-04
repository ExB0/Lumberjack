using UnityEngine;

namespace Controller
{
    public sealed class MoverAnimation
    {
        private const float SpeedDampTime = 0.15f;
        private static readonly int RunParameter = Animator.StringToHash("Run");
        private static readonly int SpeedParameter = Animator.StringToHash("Speed");

        private readonly Animator _animator;

        public MoverAnimation(Animator animator)
        {
            _animator = animator;
        }

        public void Update(bool isMoving, float deltaTime)
        {
            if (_animator == null)
                return;

            _animator.SetBool(RunParameter, isMoving);

            if (isMoving)
            {
                _animator.SetFloat(SpeedParameter, 1f);
                return;
            }

            _animator.SetFloat(SpeedParameter, 0f, SpeedDampTime, deltaTime);
        }

        public void Stop()
        {
            if (_animator == null)
                return;

            _animator.SetBool(RunParameter, false);
        }
    }
}