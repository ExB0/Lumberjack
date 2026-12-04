using UnityEngine;

namespace Controller
{
    public sealed class MoverAnimation
    {
        private const float SpeedDampTime = 0.1f;
        private static readonly int RunParameter = Animator.StringToHash("Run");
        private static readonly int SpeedParameter = Animator.StringToHash("Speed");

        private readonly Animator _animator;

        public MoverAnimation(Animator animator)
        {
            _animator = animator;
        }

        public void Update(bool isMoving, float speed, float deltaTime)
        {
            if (_animator == null)
            {
                return;
            }

            _animator.SetBool(RunParameter, isMoving);

            if (speed >= _animator.GetFloat(SpeedParameter))
            {
                _animator.SetFloat(SpeedParameter, speed);
                return;
            }

            _animator.SetFloat(SpeedParameter, speed, SpeedDampTime, deltaTime);
        }

        public void Stop()
        {
            if (_animator == null)
            {
                return;
            }

            _animator.SetBool(RunParameter, false);
            _animator.SetFloat(SpeedParameter, 0f);
        }
    }
}