using UI;
using UnityEngine;

namespace Tutorial.Succes
{
    public sealed class SuccessPresentation : PresentationElement
    {
        private const float ScaleDuration = 0.45f;
        private const float AlphaDuration = 0.2f;
        private const float StartScale = 0.55f;
        private const float OvershootStrength = 1.70158f;
        private const float OvershootShift = OvershootStrength + 1f;

        public void PlayReveal(float elapsed)
        {
            float appear = NormalizedTime(elapsed, ScaleDuration);

            SetAlpha(NormalizedTime(elapsed, AlphaDuration));
            SetScale(Mathf.LerpUnclamped(StartScale, 1f, EaseOutBack(appear)));
        }


        public void ResetState()
        {
            SetAlpha(0f);
            SetScale(StartScale);
        }

        private static float EaseOutBack(float t)
        {
            float offset = t - 1f;

            return 1f
                 + OvershootShift * offset * offset * offset
                 + OvershootStrength * offset * offset;
        }
    }
}