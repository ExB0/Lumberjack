using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using Unity.AI.Navigation;

using Spawners;

namespace Paths
{
    public class PathSpawner : MonoBehaviour
    {
        private const float ScaleDeviationThresholdSquared = 0.0001f;
        private const float VerticalSpanCrossThresholdSquared = 0.0001f;
        private const float MinimumBridgeSpanPadding = 0.01f;
        private const float EndpointGizmoRadius = 0.15f;
        private const float SegmentCenterOffset = 0.5f;
        private readonly List<GameObject> _segments = new();

        [SerializeField] private Transform _startPoint;

        [SerializeField] private Transform _endPoint;

        
        [SerializeField] private GameObject _segmentPrefab;

        [SerializeField] private ParticleSpawner _landingEffect;

        
        [SerializeField, Min(1)] private int _segmentCount = 10;

        [SerializeField, Min(0f)] private float _spawnHeight = 3f;

        [SerializeField, Min(0.01f)] private float _fallDuration = 0.35f;

        [SerializeField, Min(0f)] private float _spawnInterval = 0.15f;

        [Header("Fitted bridge (local X is the span axis)")]
        [SerializeField] private bool _fitToSpan;

        [SerializeField] private GameObject _endCapPrefab;

        [SerializeField] private bool _sequentialPlacement;

        [SerializeField] private NavMeshSurface _navigationSurface;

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

        private void OnDrawGizmosSelected()
        {
            if (_startPoint == null || _endPoint == null)
            {
                return;
            }
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(_startPoint.position, _endPoint.position);
            Gizmos.DrawWireSphere(_startPoint.position, EndpointGizmoRadius);
            Gizmos.DrawWireSphere(_endPoint.position, EndpointGizmoRadius);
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

                if (_fitToSpan)
                {
                    BuildFittedSpan();
                }
                else
                {
                    for (int index = 0; index < _segmentCount; index++)
                    {
                        float progress = (index + SegmentCenterOffset) / _segmentCount;
                        Vector3 target = Vector3.Lerp(_startPoint.position, _endPoint.position, progress);
                        AddSegment(_segmentPrefab, target, _segmentPrefab.transform.rotation,
                            _segmentPrefab.transform.localScale, index);
                    }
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

        private void BuildFittedSpan()
        {
            Vector3 span = _endPoint.position - _startPoint.position;
            float length = span.magnitude;
            Vector3 direction = span / length;
            Vector3 forward = Vector3.Cross(direction, Vector3.up).normalized;
            Quaternion rotation = Quaternion.LookRotation(forward, Vector3.Cross(forward, direction));
            float capLength = _endCapPrefab != null ? GetLength(_endCapPrefab) : 0f;
            float remaining = length - 2f * capLength;
            int count = Mathf.Max(1, Mathf.RoundToInt(remaining / GetLength(_segmentPrefab)));
            float step = remaining / count;
            float offset = 0f;
            int index = 0;

            if (_endCapPrefab != null)
            {
                AddFittedSegment(_endCapPrefab, capLength, offset, direction, rotation, index++);
                offset += capLength;
            }

            for (int i = 0; i < count; i++)
            {
                AddFittedSegment(_segmentPrefab, step, offset, direction, rotation, index++);
                offset += step;
            }

            if (_endCapPrefab != null)
            {
                AddFittedSegment(_endCapPrefab, capLength, offset, direction, rotation, index);
            }
        }

        private void AddFittedSegment(GameObject prefab, float length, float offset,
            Vector3 direction, Quaternion rotation, int index)
        {
            Vector3 scale = prefab.transform.localScale;
            scale.x *= length / GetLength(prefab);
            Vector3 target = _startPoint.position + direction * (offset + length * 0.5f);
            AddSegment(prefab, target, rotation, scale, index);
        }

        private void AddSegment(GameObject prefab, Vector3 target, Quaternion rotation,
            Vector3 scale, int index)
        {
            GameObject instance = Instantiate(prefab, target + Vector3.up * _spawnHeight,
                rotation, transform);
            instance.name = prefab.name + " " + (index + 1);
            instance.transform.localScale = scale;
            _segments.Add(instance);
            Sequence animation = instance.GetComponent<PathSegment>().CreateAnimation(
                target, _fallDuration, _landingEffect, _sequentialPlacement);

            if (_sequentialPlacement)
            {
                if (index > 0)
                {
                    _sequence.AppendInterval(_spawnInterval);
                }
                _sequence.Append(animation);
            }
            else
            {
                _sequence.Insert(index * _spawnInterval, animation);
            }
        }

        private static float GetLength(GameObject prefab)
        {
            return prefab.GetComponent<BoxCollider>().size.x * prefab.transform.localScale.x;
        }

        private static bool IsFittedPrefab(GameObject prefab)
        {
            if (prefab == null || !prefab.TryGetComponent(out PathSegment segment) ||
                !segment.HasSurface || !segment.HasCenteredBoxSurface)
            {
                return false;
            }

            Vector3 scale = prefab.transform.localScale;
            return scale.x > 0f && scale.y > 0f && scale.z > 0f;
        }

        private bool ValidateConfiguration()
        {
            if (_startPoint == null || _endPoint == null ||
                _segmentPrefab == null ||
                (!_fitToSpan && _segmentCount < 1) || _fallDuration <= 0f || _spawnHeight < 0f ||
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

            if (_fitToSpan)
            {
                if (!IsFittedPrefab(_segmentPrefab) ||
                    (_endCapPrefab != null && !IsFittedPrefab(_endCapPrefab)) ||
                    (transform.lossyScale - Vector3.one).sqrMagnitude > ScaleDeviationThresholdSquared)
                {
                    return false;
                }

                Vector3 span = _endPoint.position - _startPoint.position;
                if (Vector3.Cross(span.normalized, Vector3.up).sqrMagnitude < VerticalSpanCrossThresholdSquared)
                {
                    return false;
                }

                float capLength = _endCapPrefab != null ? GetLength(_endCapPrefab) : 0f;
                if (Vector3.Distance(_startPoint.position, _endPoint.position) <= 2f * capLength + MinimumBridgeSpanPadding)
                {
                    return false;
                }
            }

            return true;
        }

        private void ClearFailedBuild()
        {
            _sequence?.Kill();
            _sequence = null;

            foreach (GameObject segment in _segments)
            {
                segment.SetActive(false);
                Destroy(segment);
            }

            _segments.Clear();
            IsBuilding = false;
        }

        private void OnBuilt()
        {
            _sequence = null;
            IsBuilding = false;
            IsBuilt = true;

            Built?.Invoke();

            // Purchase listeners remove the passage blockers before collecting geometry.
            if (_navigationSurface != null)
            {
                Physics.SyncTransforms();
                _navigationSurface.BuildNavMesh();
            }
        }

    }
}
