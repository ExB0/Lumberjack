using UnityEngine;

namespace Controller
{
    public sealed class MoverAnimation
    {
        private const float SpeedDampTime = 0.1f;
        private static readonly int s_runParameter = Animator.StringToHash("Run");
        private static readonly int s_speedParameter = Animator.StringToHash("Speed");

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

            _animator.SetBool(s_runParameter, isMoving);

            if (speed >= _animator.GetFloat(s_speedParameter))
            {
                _animator.SetFloat(s_speedParameter, speed);
                return;
            }

            _animator.SetFloat(s_speedParameter, speed, SpeedDampTime, deltaTime);
        }

        public void Stop()
        {
            if (_animator == null)
            {
                return;
            }

            _animator.SetBool(s_runParameter, false);
            _animator.SetFloat(s_speedParameter, 0f);
        }
    }
}