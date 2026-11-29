using UnityEngine;

namespace Tutorial.Glint
{
    public sealed class GlintPresentation : PresentationElement
    {
        private const float Period = 6f;
        private const float FlashDuration = 1.1f;
        private const float FlashAlpha = 0.85f;
        private const float BaseScale = 0.7f;
        private const float ScaleGain = 0.4f;
        private const float RotationDegrees = 18f;

        public void Tick(float elapsed)
        {
            float shine = Mathf.Repeat(elapsed, Period);

            float alpha = shine < FlashDuration
                ? Mathf.Sin(shine / FlashDuration * Mathf.PI) * FlashAlpha
                : 0f;

            SetAlpha(alpha);
            SetScale(BaseScale + alpha * ScaleGain);
            SetRotation(shine * RotationDegrees);
        }
    }
}