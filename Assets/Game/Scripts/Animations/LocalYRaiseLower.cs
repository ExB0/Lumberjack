using System.Collections;
using Audio;
using UnityEngine;

namespace Animations
{
    public class LocalYRaiseLower : MonoBehaviour
    {
        [SerializeField] private ParticleSystem _particleSystem;
        [SerializeField] private ContinuousRotation _physicalContinuousRotation;
        [SerializeField] private ContinuousRotation _visuallyContinuousRotation;
        [SerializeField] private float _startDelay = 1f;
        [SerializeField] private float _holdAtTop = 0.5f;
        [SerializeField] private float _raiseHeight = 1f;
        [SerializeField] private float _raiseDuration = 1f;
        [SerializeField] private float _lowerDuration = 1f;
        [SerializeField] private bool _loop = true;

        private Vector3 _startLocalPosition;
        private Coroutine _routine;
        private Voiceover _voiceover;
        private WaitForSeconds _holdAtTopWait;
        private WaitForSeconds _startDelayWait;

        private void Awake()
        {
            _holdAtTopWait = new WaitForSeconds(_holdAtTop);
            _startDelayWait = new WaitForSeconds(_startDelay);

            _startLocalPosition = transform.localPosition;
            _voiceover = GetComponent<Voiceover>();
        }

        private void OnEnable()
        {
            _routine = StartCoroutine(Cycle());
        }

        private void OnDisable()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
            }

            transform.localPosition = _startLocalPosition;
        }

        private IEnumerator Cycle()
        {
            while (isActiveAndEnabled)
            {
                if (_voiceover != null)
                {
                    _voiceover.Play();
                }

                yield return _startDelayWait;

                ParticleSystemStop();

                _physicalContinuousRotation.TurnOff();
                _visuallyContinuousRotation.Stop();

                if (_voiceover != null)
                {
                    _voiceover.Stop();
                }

                Vector3 topPosition = _startLocalPosition + (Vector3.up * _raiseHeight);

                yield return MoveLocalY(_startLocalPosition, topPosition, _raiseDuration);

                if (_holdAtTop > 0f)
                {
                    yield return _holdAtTopWait;
                }

                yield return MoveLocalY(topPosition, _startLocalPosition, _lowerDuration);

                if (_voiceover != null)
                {
                    _voiceover.Play();
                }

                ParticleSystemPlay();

                _physicalContinuousRotation.TurnOn();
                _visuallyContinuousRotation.Play();

                if (!_loop)
                {
                    yield break;
                }
            }
        }

        private IEnumerator MoveLocalY(Vector3 from, Vector3 to, float duration)
        {
            if (duration <= 0f)
            {
                transform.localPosition = to;
                yield break;
            }

            float t = 0f;

            while (t < 1f)
            {
                t += Time.deltaTime / duration;

                float smooth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

                transform.localPosition = Vector3.LerpUnclamped(from, to, smooth);

                yield return null;
            }

            transform.localPosition = to;
        }

        private void ParticleSystemStop()
        {
            _particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void ParticleSystemPlay()
        {
            _particleSystem.Play();
        }
    }
}