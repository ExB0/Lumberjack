using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

using Spawners;

namespace Paths
{
    public class PathSpawner : MonoBehaviour
    {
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
        }

        public void Play()
        {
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
        }
    }
}