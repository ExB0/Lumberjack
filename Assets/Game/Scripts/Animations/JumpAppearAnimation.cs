using DG.Tweening;
using UnityEngine;

namespace Animations
{
    internal sealed class JumpAppearAnimation : IAppearAnimation
    {
        private readonly float _height;
        private readonly float _riseDuration;
        private readonly Ease _riseEase;
        private readonly float _fallDuration;
        private readonly Ease _fallEase;

        public JumpAppearAnimation(float height, float riseDuration, Ease riseEase, float fallDuration, Ease fallEase)
        {
            _height = height;
            _riseDuration = riseDuration;
            _riseEase = riseEase;
            _fallDuration = fallDuration;
            _fallEase = fallEase;
        }

        public void AddTo(Sequence sequence, Transform target)
        {
            float startY = target.position.y;
            sequence.Join(target.DOMoveY(startY + _height, _riseDuration).SetEase(_riseEase));
            sequence.Append(target.DOMoveY(startY, _fallDuration).SetEase(_fallEase));
        }
    }
}