using UnityEngine;

namespace UI.Stars
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SparkleAnimator : MonoBehaviour
    {
        private const float FadeInEndTime = 0.35f;
        private const float FadeOutStartTime = 0.7f;
        private const float MinimumScalePulse = 0.5f;
        private const float ScalePulseAmplitude = 0.5f;

        private SpriteRenderer _sr;
        private float _life;
        private float _t;

        public AnimationCurve fadeIn = AnimationCurve.EaseInOut(0, 0, FadeInEndTime, 1);
        public AnimationCurve fadeOut = AnimationCurve.EaseInOut(FadeOutStartTime, 1, 1f, 0);

        public void Play(float lifetime)
        {
            _sr = GetComponent<SpriteRenderer>();
            _life = lifetime;
            _t = 0f;
        }

        private void Update()
        {
            if (_life <= 0f)
            {
                return;
            }

            _t += Time.deltaTime;
            float p = Mathf.Clamp01(_t / _life);

            float alpha = fadeIn.Evaluate(p) * fadeOut.Evaluate(p);

            float scalePulse = Mathf.Sin(p * Mathf.PI);

            if (_sr != null)
            {
                var c = _sr.color;
                c.a = alpha;
                _sr.color = c;

                transform.localScale = Vector3.one * (MinimumScalePulse + scalePulse * ScalePulseAmplitude)
                                     * transform.localScale.magnitude / Mathf.Sqrt(3);
            }

            if (p >= 1f)
            {
                Destroy(gameObject);
                _life = 0f;
            }
        }
    }
}