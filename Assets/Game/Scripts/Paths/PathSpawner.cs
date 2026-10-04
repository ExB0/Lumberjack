using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

<<<<<<< HEAD
using Effects;

=======
>>>>>>> cc3be8eaaeda628e807a2a274085b50aa769e32e
namespace Paths
{
    public class PathSpawner : MonoBehaviour
    {
<<<<<<< HEAD
        private const float SegmentCenterOffset = 0.5f;

        private readonly List<GameObject> Segments = new();

        [SerializeField] private Transform _startPoint;
        [SerializeField] private Transform _endPoint;
        
        [SerializeField] private GameObject _segmentPrefab;
        [SerializeField] private ParticleSpawner _landingEffect;
        
        [SerializeField, Min(1)] private int _segmentCount = 10;
        [SerializeField, Min(0f)] private float _spawnHeight = 3f;
        [SerializeField, Min(0.01f)] private float _fallDuration = 0.35f;
        [SerializeField, Min(0f)] private float _spawnInterval = 0.15f;

        private Sequence _sequence;
        private bool _isConfigured;

        public event Action Built;

        public bool IsBuilding { get; private set; }
        public bool IsBuilt { get; private set; }

        public bool CanBuild =>
            _isConfigured &&
            isActiveAndEnabled &&
            !IsBuilding &&
            !IsBuilt;

        private void Awake()
        {
            _isConfigured = ValidateConfiguration();

            if (!_isConfigured)
            {
                Debug.LogError(
                    "PathSpawner: назначь точки и префабы с PathSegment.",
                    this);
            }
        }

        private void OnEnable()
        {
            _sequence?.Play();
        }

        private void OnDisable()
        {
            _sequence?.Pause();
        }

        private void OnDestroy()
        {
            _sequence?.Kill();
=======
        [SerializeField] private Transform pointA;
        [SerializeField] private Transform pointB;

        [Header("Префабы")]
        [SerializeField] private GameObject[] segmentPrefabs;

        [Header("Партиклы")]
        [SerializeField] private ParticleSystem landParticlePrefab;

        [Header("Настройки")]
        [SerializeField] private int segmentCount = 10;
        [SerializeField] private float spawnHeight = 3f;
        [SerializeField] private float fallDuration = 0.35f;
        [SerializeField] private float delayBetween = 0.15f;

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(2);
            Play();
>>>>>>> cc3be8eaaeda628e807a2a274085b50aa769e32e
        }

        public void Play()
        {
<<<<<<< HEAD
            TryPlay();
        }

        public bool TryPlay()
        {
            if (!CanBuild)
            {
                return false;
            }

            IsBuilding = true;

            try
            {
                _sequence = DOTween.Sequence();
                _sequence.Pause();

                for (int index = 0; index < _segmentCount; index++)
                {
                    float progress =
                        (index + SegmentCenterOffset) / _segmentCount;

                    Vector3 target = Vector3.Lerp(
                        _startPoint.position,
                        _endPoint.position,
                        progress);

                    PathSegment segment = CreateSegment(target);

                    Sequence animation = segment.CreateAnimation(
                        target, _fallDuration, _landingEffect);

                    _sequence.Insert(index * _spawnInterval, animation);
                }

                _sequence.OnComplete(OnBuilt);
                _sequence.Play();

                return true;
            }
            catch (Exception exception)
            {
                ClearFailedBuild();
                Debug.LogException(exception, this);

                return false;
            }
        }

        private PathSegment CreateSegment(Vector3 target)
        {
            Vector3 position = target + Vector3.up * _spawnHeight;

            GameObject instance = Instantiate(
                _segmentPrefab,
                position,
                _segmentPrefab.transform.rotation,
                transform);

            Segments.Add(instance);

            return instance.GetComponent<PathSegment>();
        }

        private bool ValidateConfiguration()
        {
            if (_startPoint == null || _endPoint == null ||
                _segmentPrefab == null ||
                _segmentCount < 1 || _fallDuration <= 0f ||
                _spawnInterval < 0f ||
                _startPoint.position == _endPoint.position)
            {
                return false;
            }

            if (!_segmentPrefab.TryGetComponent(out PathSegment segment) ||
                !segment.HasSurface)
            {
                return false;
            }

            return true;
        }

        private void ClearFailedBuild()
        {
            _sequence?.Kill();
            _sequence = null;

            foreach (GameObject segment in Segments)
            {
                segment.SetActive(false);
                Destroy(segment);
            }

            Segments.Clear();
            IsBuilding = false;
        }

        private void OnBuilt()
        {
            _sequence = null;
            IsBuilding = false;
            IsBuilt = true;

            Built?.Invoke();
=======
            for (int i = 0; i < segmentCount; i++)
            {
                ScheduleSegment(i);
            }
        }

        private void ScheduleSegment(int index)
        {
            float delay = index * delayBetween;
            DOVirtual.DelayedCall(delay, () => SpawnSegment(index));
        }

        private void SpawnSegment(int index)
        {
            Vector3 start = pointA.position;
            Vector3 end = pointB.position;

            float t = (index + 0.5f) / segmentCount;
            Vector3 targetPos = Vector3.Lerp(start, end, t);
            Vector3 spawnPos = targetPos + Vector3.up * spawnHeight;

            GameObject seg = CreateSegment(spawnPos);

            AnimateFall(seg, targetPos);
        }

        private GameObject CreateSegment(Vector3 spawnPos)
        {
            GameObject prefab = GetRandomPrefab();
            GameObject seg = Instantiate(prefab, spawnPos, Quaternion.identity);
            seg.transform.SetParent(transform);
            seg.SetActive(false);
            seg.SetActive(true);

            return seg;
        }

        private GameObject GetRandomPrefab()
        {
            return segmentPrefabs[Random.Range(0, segmentPrefabs.Length)];
        }


        private void AnimateFall(GameObject seg, Vector3 targetPos)
        {
            seg.transform
                .DOMove(targetPos, fallDuration)
                .SetEase(Ease.InQuad)
                .OnComplete(() => OnSegmentLanded(seg, targetPos));
        }

        private void OnSegmentLanded(GameObject seg, Vector3 targetPos)
        {
            SpawnParticle(targetPos);
            AnimateBounce(seg, targetPos);
        }

        private void AnimateBounce(GameObject seg, Vector3 targetPos)
        {
            seg.transform
                .DOMove(targetPos + Vector3.up * 0.15f, 0.1f)
                .SetLoops(2, LoopType.Yoyo);
        }

        private void SpawnParticle(Vector3 position)
        {
            if (landParticlePrefab == null)
                return;

            ParticleSystem particle = Instantiate(landParticlePrefab, position, Quaternion.identity);
            Destroy(particle.gameObject, GetParticleLifetime(particle));
        }

        private float GetParticleLifetime(ParticleSystem particle)
        {
            return particle.main.duration + particle.main.startLifetime.constantMax;

>>>>>>> cc3be8eaaeda628e807a2a274085b50aa769e32e
        }
    }
}