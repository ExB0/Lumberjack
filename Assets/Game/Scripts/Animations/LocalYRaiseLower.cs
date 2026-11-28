using Audio;
using System.Collections;
using UnityEngine;

namespace Animations
{
    public class LocalYRaiseLower : MonoBehaviour
    {
        [Header("Particle System")]
        [Tooltip("Система частиц, которую нужно выключать во время подъёма")]
        [SerializeField] private ParticleSystem _particleSystem;
        [SerializeField] private ContinuousRotation _physicalContinuousRotation;
        [SerializeField] private ContinuousRotation _visuallyContinuousRotation;

        [Header("Timing")]
        [Tooltip("Сколько ждать до начала подъёма")]
        [SerializeField] private float startDelay = 1f;

        [Tooltip("Пауза в верхней точке перед опусканием")]
        [SerializeField] private float holdAtTop = 0.5f;

        [Header("Movement (local Y)")]
        [Tooltip("На сколько поднять по локальной оси Y")]
        [SerializeField] private float raiseHeight = 1f;

        [Tooltip("Время подъёма")]
        [SerializeField] private float raiseDuration = 1f;

        [Tooltip("Время опускания")]
        [SerializeField] private float lowerDuration = 1f;

        [Header("Loop")]
        [SerializeField] private bool loop = true;

        private Vector3 startLocalPosition;
        private Coroutine routine;
        private Voiceover _voiceover;

        private WaitForSeconds _holdAtTopWait;
        private WaitForSeconds _startDelayWait;

        private void Awake()
        {
            _holdAtTopWait = new WaitForSeconds(holdAtTop);
            _startDelayWait = new WaitForSeconds(startDelay);

            startLocalPosition = transform.localPosition;
            _voiceover = GetComponent<Voiceover>();
        }

        private void OnEnable()
        {
            routine = StartCoroutine(Cycle());
        }

        private void OnDisable()
        {
            if (routine != null)
            {
                StopCoroutine(routine);
            }

            transform.localPosition = startLocalPosition;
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

                Vector3 topPosition = startLocalPosition + Vector3.up * raiseHeight;
                yield return MoveLocalY(startLocalPosition, topPosition, raiseDuration);

                if (holdAtTop > 0f)
                {
                    yield return _holdAtTopWait;
                }

                yield return MoveLocalY(topPosition, startLocalPosition, lowerDuration);

                if (_voiceover != null)
                {
                    _voiceover.Play();
                }

                ParticleSystemPlay();
                _physicalContinuousRotation.TurnOn();
                _visuallyContinuousRotation.Play();


                if (!loop)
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
