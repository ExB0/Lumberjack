using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Paths
{
    public class FloorFallController : MonoBehaviour
    {
        private const float ParticleOriginGizmoRadius = 0.15f;
        private const float MinimumFallDistance = 0.0001f;
        private const float ImpactParticleLifetime = 0.5f;

        [Header("Настройки анимации")]
        [SerializeField] private float _fallDelay = 0.1f;

        [SerializeField] private float _liftHeight = 2f;

        [Header("Падение")]
        [Tooltip("Ускорение падения. Больше = быстрее разгоняется. 9.81 = реальная гравитация")]
        [SerializeField] private float _gravity = 30f;

        [Tooltip("Максимальная скорость падения")]
        [SerializeField] private float _maxFallSpeed = 40f;

        [Header("Резкая остановка (impact)")]
        [Tooltip("Небольшое проседание вниз при ударе")]
        [SerializeField] private float _impactSquash = 0.08f;

        [Tooltip("Длительность проседания и возврата")]
        [SerializeField] private float _impactDuration = 0.12f;

        [Header("Вращение при падении")]
        [SerializeField] private bool _addRotation = true;

        [SerializeField] private Vector3 _rotationSpeed = new(45f, 90f, 30f);

        [Header("Частицы")]
        [SerializeField] private ParticleSystem _landParticlesPrefab;

        [Header("Позиционирование частиц (локально к сегменту)")]
        [Tooltip("Локальная позиция частиц относительно сегмента")]
        [SerializeField] private Vector3 _particleLocalPosition = new(-1.6f, -0.8f, -1.6f);

        [Tooltip("Локальный поворот частиц относительно сегмента")]
        [SerializeField] private Vector3 _particleLocalRotation = new(0f, 90f, 0f);

        [Tooltip("Локальный масштаб частиц")]
        [SerializeField] private Vector3 _particleLocalScale = Vector3.one;

        [SerializeField] private GameObject _navigationBlocker;

        private WaitForSeconds _fallDelayWait;
        private int _remainingLandings;
        private List<Segment> _segments;
        private Dictionary<Segment, Vector3> _startPositions;
        private Dictionary<Segment, Quaternion> _startRotations;
        private bool _isPlaying = false;

        public event Action<Segment> SegmentLanded;
        public event Action<Segment> SegmentLandedEnd;

        internal bool IsBuilding => _isPlaying || _remainingLandings > 0;

        private void Awake()
        {
            _fallDelayWait = new WaitForSeconds(_fallDelay);

            _segments = new List<Segment>();
            _startPositions = new Dictionary<Segment, Vector3>();
            _startRotations = new Dictionary<Segment, Quaternion>();

            CollectSegments();

            gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            StartFall();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;

            Segment[] foundSegments = GetComponentsInChildren<Segment>(true);
            foreach (Segment segment in foundSegments)
            {
                if (segment == null)
                {
                    continue;
                }

                Vector3 worldPos = segment.transform.TransformPoint(_particleLocalPosition);
                Gizmos.DrawWireSphere(worldPos, ParticleOriginGizmoRadius);
                Gizmos.DrawLine(segment.transform.position, worldPos);
            }
        }

        public void CollectSegments()
        {
            _segments.Clear();
            _startPositions.Clear();
            _startRotations.Clear();

            Segment[] foundSegments = GetComponentsInChildren<Segment>(true);

            foreach (Segment segment in foundSegments)
            {
                _startPositions[segment] = segment.transform.position;
                _startRotations[segment] = segment.transform.rotation;

                _segments.Add(segment);

                segment.transform.position = segment.transform.position + Vector3.up * _liftHeight;

                segment.gameObject.SetActive(false);
            }
        }

        public void StartFall()
        {
            if (IsBuilding)
            {
                return;
            }
            StartCoroutine(FallSequence());
        }

        public void ResetAll()
        {
            StopAllCoroutines();
            _isPlaying = false;
            _remainingLandings = 0;
            if (_navigationBlocker != null)
            {
                _navigationBlocker.SetActive(true);
            }

            foreach (Segment segment in _segments)
            {
                if (segment == null)
                {
                    continue;
                }

                segment.gameObject.SetActive(false);
                segment.transform.SetPositionAndRotation(_startPositions[segment] + Vector3.up * _liftHeight, _startRotations[segment]);
            }
        }

        private IEnumerator FallSequence()
        {
            _isPlaying = true;
            _remainingLandings = _segments.FindAll(segment => segment != null).Count;

            foreach (Segment segment in _segments)
            {
                if (segment == null)
                {
                    continue;
                }

                segment.gameObject.SetActive(true);

                Vector3 liftedPos = _startPositions[segment] + Vector3.up * _liftHeight;
                Vector3 targetPos = _startPositions[segment];

                segment.transform.SetPositionAndRotation(liftedPos, _startRotations[segment]);
                StartCoroutine(AnimateFall(segment, liftedPos, targetPos));

                yield return _fallDelayWait;
            }

            SegmentLandedEnd?.Invoke(null);

            _isPlaying = false;
        }

        private IEnumerator AnimateFall(Segment segment, Vector3 startPos, Vector3 endPos)
        {
            float distance = Vector3.Distance(startPos, endPos);

            float distanceToMaxSpeed = (_maxFallSpeed * _maxFallSpeed) / (2f * _gravity);

            float timeToMaxSpeed;
            float timeAtMaxSpeed;
            float distanceAtMaxSpeed;

            if (distance <= MinimumFallDistance || _gravity <= 0f || _maxFallSpeed <= 0f)
            {
                Debug.LogError($"[FloorFall] Bad params: dist={distance}, g={_gravity}, vmax={_maxFallSpeed}", this);
                segment.transform.SetPositionAndRotation(endPos, _startRotations[segment]);
                _remainingLandings--;
                yield break;
            }

            if (distanceToMaxSpeed >= distance)
            {
                timeToMaxSpeed = Mathf.Sqrt(2f * distance / _gravity);
                timeAtMaxSpeed = 0f;
                distanceAtMaxSpeed = distance;
            }
            else
            {
                timeToMaxSpeed = _maxFallSpeed / _gravity;
                distanceAtMaxSpeed = distanceToMaxSpeed;
                timeAtMaxSpeed = (distance - distanceToMaxSpeed) / _maxFallSpeed;
            }

            float totalTime = timeToMaxSpeed + timeAtMaxSpeed;

            float elapsed = 0f;
            Quaternion startRot = segment.transform.rotation;
            float currentFallDistance = 0f;

            while (elapsed < totalTime)
            {
                if (segment == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                float tClamped = Mathf.Min(elapsed, totalTime);

                if (tClamped <= timeToMaxSpeed)
                {
                    currentFallDistance = 0.5f * _gravity * tClamped * tClamped;
                }
                else
                {
                    float extraTime = tClamped - timeToMaxSpeed;
                    currentFallDistance = distanceAtMaxSpeed + _maxFallSpeed * extraTime;
                }

                currentFallDistance = Mathf.Min(currentFallDistance, distance);

                float progress = currentFallDistance / distance;
                segment.transform.position = Vector3.Lerp(startPos, endPos, progress);

                if (_addRotation)
                {
                    Quaternion spinRot = startRot * Quaternion.Euler(_rotationSpeed * elapsed * progress);
                    segment.transform.rotation = Quaternion.Slerp(spinRot, _startRotations[segment], progress * progress);
                }

                yield return null;
            }

            if (segment == null)
            {
                yield break;
            }

            segment.transform.SetPositionAndRotation(endPos, _startRotations[segment]);
            SegmentLanded?.Invoke(segment);
            SpawnLandParticles(segment);

            if (_impactSquash > 0f)
            {
                yield return StartCoroutine(ImpactSquash(segment, endPos));
            }

            _remainingLandings--;

            if (_remainingLandings == 0)
            {
                if (_navigationBlocker != null)
                {
                    _navigationBlocker.SetActive(false);
                }
            }
        }

        private IEnumerator ImpactSquash(Segment segment, Vector3 groundPos)
        {
            Vector3 squashedPos = groundPos + Vector3.down * _impactSquash;
            float half = _impactDuration * 0.5f;
            float elapsed = 0f;

            while (elapsed < half)
            {
                if (segment == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / half);
                segment.transform.position = Vector3.Lerp(groundPos, squashedPos, t);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < half)
            {
                if (segment == null)
                {
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / half);
                segment.transform.position = Vector3.Lerp(squashedPos, groundPos, t);
                yield return null;
            }

            if (segment != null)
            {
                segment.transform.position = groundPos;
            }
        }

        private void SpawnLandParticles(Segment segment)
        {
            if (_landParticlesPrefab == null)
            {
                return;
            }

            ParticleSystem particles = Instantiate(_landParticlesPrefab, segment.transform);

            particles.transform.SetLocalPositionAndRotation(_particleLocalPosition, Quaternion.Euler(_particleLocalRotation));
            particles.transform.localScale = _particleLocalScale;

            particles.transform.SetParent(null, true);

            particles.Play();

            Destroy(particles.gameObject, ImpactParticleLifetime);
        }
    }
}