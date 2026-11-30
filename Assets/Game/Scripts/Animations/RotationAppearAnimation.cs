using DG.Tweening;
using UnityEngine;

namespace Animations
{
    internal sealed class RotationAppearAnimation : IAppearAnimation
    {
        private readonly Quaternion _placement;
        private readonly Quaternion _initial;
        private readonly float _angle;
        private readonly float _duration;
        private readonly Ease _ease;

        public RotationAppearAnimation(Quaternion placement, Quaternion initial, float angle, float duration, Ease ease)
        {
            _placement = placement;
            _initial = initial;
            _angle = angle;
            _duration = duration;
            _ease = ease;
        }

        public void AddTo(Sequence sequence, Transform target)
        {
            Tween rotation = DOVirtual.Float(0f, 1f, _duration, progress =>
            {
                Quaternion spin = Quaternion.Euler(0f, _angle * progress, 0f);
                Quaternion tilt = Quaternion.Slerp(_initial, Quaternion.identity, progress);

                target.rotation = _placement * spin * tilt;
            });

            sequence.Join(rotation.SetEase(_ease));
        }
    }
}