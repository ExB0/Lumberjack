using DG.Tweening;
using UnityEngine;

namespace Animations
{
    internal sealed class ScaleAppearAnimation : IAppearAnimation
    {
        private readonly Vector3 _scale;
        private readonly float _duration;
        private readonly Ease _ease;

        public ScaleAppearAnimation(Vector3 scale, float duration, Ease ease)
        {
            _scale = scale;
            _duration = duration;
            _ease = ease;
        }

        public void AddTo(Sequence sequence, Transform target)
        {
            sequence.Join(target.DOScale(_scale, _duration).SetEase(_ease));
        }
    }
}