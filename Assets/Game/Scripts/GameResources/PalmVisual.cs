using System;
using System.Collections.Generic;
using DG.Tweening;
using Spawners;
using UnityEngine;

namespace GameResources
{
    [DisallowMultipleComponent]
    public sealed class PalmVisual : MonoBehaviour, IResourceVisual
    {
        private const int TargetContactSampleCount = 512;
        private const float MinimumSampleHeightAboveCut = 0.65f;
        private const float MinimumFallDuration = 0.01f;
        private const float CrownStartFraction = 0.75f;
        private const float MinimumLeanHeight = 0.01f;
        private const float MinimumLeanToHeightRatio = 0.18f;
        private const float MinimumLeanYawDegrees = -30f;
        private const float MaximumLeanYawDegrees = 30f;
        private const float FallbackFallAngle = 85f;
        private const float FallAngleSearchStep = 2f;
        private const int ContactAngleRefinementSteps = 7;
        private const float GroundContactClearance = 0.03f;
        private const float DegreesPerTurn = 360f;
        private const float RadiansPerTurn = Mathf.PI * 2f;

        private readonly List<Vector3> _contactSamples = new();

        [SerializeField] private GameObject _stumpPrefab;
        [SerializeField] private Vector3 _cutLocalPosition = new(0f, 0.35f, 0f);
        [SerializeField] private Vector3 _hitLocalPosition = new(0f, 2f, 0f);
        [SerializeField]
        [Min(0f)]
        private float _shakeAngle = 4f;
        [SerializeField]
        [Min(0f)]
        private float _destroyDelay = 0.3f;
        [SerializeField]
        [Min(0.01f)]
        private float _fallDuration = 0.85f;
        [SerializeField]
        [Min(0.01f)]
        private float _shakeDuration = 0.18f;
        [SerializeField]
        [Range(30f, 110f)]
        private float _maximumFallAngle = 95f;

        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private Vector3 _startScale;
        private ParticleSpawner _particles;
        private Collider[] _colliders;
        private bool[] _colliderEnabled;
        private GameObject _stump;
        private Tween _shake;
        private Sequence _fall;
        private bool _destroying;

        public void PlayHit()
        {
            if (_destroying)
            {
                return;
            }

            _shake?.Kill();
            transform.localRotation = _startRotation;

            _shake = DOVirtual.Float(
                0f,
                1f,
                _shakeDuration,
                progress =>
            {
                float angle = Mathf.Sin(progress * RadiansPerTurn) * _shakeAngle;
                transform.localRotation = _startRotation * Quaternion.Euler(0f, 0f, angle);
            }).SetEase(Ease.Linear).SetRecyclable(false).OnComplete(
                () =>
                {
                    transform.localRotation = _startRotation;
                    _shake = null;
                });

            _particles?.PlayAttached(transform, _hitLocalPosition);
        }

        public void PlayDestroy(Action onComplete)
        {
            if (_destroying)
            {
                return;
            }

            _destroying = true;
            _shake?.Kill();
            _shake = null;
            transform.localRotation = _startRotation;

            if (_stumpPrefab != null)
            {
                if (_stump == null)
                {
                    _stump = Instantiate(_stumpPrefab, transform.parent);
                }

                _stump.transform.SetPositionAndRotation(transform.position, transform.rotation);
                _stump.transform.localScale = transform.localScale;
                _stump.SetActive(true);
            }

            foreach (Collider collider in _colliders)
            {
                if (collider != null)
                {
                    collider.enabled = false;
                }
            }

            Vector3 origin = transform.position;
            Quaternion rotation = transform.rotation;
            Vector3 pivot = transform.TransformPoint(_cutLocalPosition);
            Vector3 direction = GetFallDirection(pivot);
            Vector3 axis = Vector3.Cross(Vector3.up, direction);
            float angle = FindContactAngle(pivot, axis, origin.y);
            _fall = DOTween.Sequence().SetRecyclable(false);

            _fall.Append(
                DOVirtual.Float(
                    0f,
                    angle,
                    Mathf.Max(MinimumFallDuration, _fallDuration),
                    value =>
            {
                Quaternion delta = Quaternion.AngleAxis(value, axis);
                transform.SetPositionAndRotation(pivot + (delta * (origin - pivot)), delta * rotation);
            }).SetEase(Ease.InQuad));
            _fall.AppendInterval(Mathf.Max(0f, _destroyDelay));
            _fall.OnComplete(
                () =>
            {
                _fall = null;
                onComplete?.Invoke();
            });
        }

        public void ResetToStart()
        {
            StopTweens();
            _destroying = false;
            if (_stump != null)
            {
                _stump.SetActive(false);
            }

            transform.SetLocalPositionAndRotation(_startPosition, _startRotation);
            transform.localScale = _startScale;
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null)
                {
                    _colliders[i].enabled = _colliderEnabled[i];
                }
            }
        }

        private static bool TouchesGround(float angle, Vector3 pivot, Vector3 axis, Vector3[] offsets, float groundY)
        {
            Quaternion delta = Quaternion.AngleAxis(angle, axis);
            foreach (Vector3 offset in offsets)
            {
                if ((pivot + (delta * offset)).y < groundY + GroundContactClearance)
                {
                    return true;
                }
            }

            return false;
        }

        private void Awake()
        {
            _startPosition = transform.localPosition;
            _startRotation = transform.localRotation;
            _startScale = transform.localScale;
            _particles = GetComponentInChildren<ParticleSpawner>(true);
            _colliders = GetComponentsInChildren<Collider>(true);
            _colliderEnabled = new bool[_colliders.Length];
            for (int i = 0; i < _colliders.Length; i++)
            {
                _colliderEnabled[i] = _colliders[i].enabled;
            }

            foreach (MeshFilter filter in GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.gameObject.activeInHierarchy || filter.sharedMesh == null || !filter.sharedMesh.isReadable)
                {
                    continue;
                }

                Vector3[] vertices = filter.sharedMesh.vertices;
                int stride = Mathf.Max(1, vertices.Length / TargetContactSampleCount);

                for (int i = 0; i < vertices.Length; i += stride)
                {
                    Vector3 point = transform.InverseTransformPoint(filter.transform.TransformPoint(vertices[i]));

                    if (point.y > _cutLocalPosition.y + MinimumSampleHeightAboveCut)
                    {
                        _contactSamples.Add(point);
                    }
                }
            }
        }

        private void OnDisable() => StopTweens();

        private void OnDestroy()
        {
            StopTweens();
            if (_stump != null)
            {
                Destroy(_stump);
            }
        }

        private Vector3 GetFallDirection(Vector3 pivot)
        {
            float top = _cutLocalPosition.y;
            foreach (Vector3 point in _contactSamples)
            {
                top = Mathf.Max(top, point.y);
            }

            float crownStart = Mathf.Lerp(_cutLocalPosition.y, top, CrownStartFraction);
            Vector3 crown = Vector3.zero;
            int count = 0;
            foreach (Vector3 point in _contactSamples)
            {
                if (point.y < crownStart)
                {
                    continue;
                }

                crown += transform.TransformPoint(point);
                count++;
            }

            if (count > 0)
            {
                Vector3 lean = (crown / count) - pivot;
                float height = Mathf.Max(MinimumLeanHeight, lean.y);
                lean.y = 0f;

                // Bent trunks must fall with their existing centre of mass.
                if (lean.magnitude > height * MinimumLeanToHeightRatio)
                {
                    return Quaternion.AngleAxis(
                        UnityEngine.Random.Range(MinimumLeanYawDegrees, MaximumLeanYawDegrees),
                        Vector3.up) * lean.normalized;
                }
            }

            return Quaternion.Euler(0f, UnityEngine.Random.Range(0f, DegreesPerTurn), 0f) * Vector3.forward;
        }

        private float FindContactAngle(Vector3 pivot, Vector3 axis, float groundY)
        {
            if (_contactSamples.Count == 0)
            {
                return Mathf.Min(FallbackFallAngle, _maximumFallAngle);
            }

            Vector3[] offsets = new Vector3[_contactSamples.Count];
            for (int i = 0; i < offsets.Length; i++)
            {
                offsets[i] = transform.TransformPoint(_contactSamples[i]) - pivot;
            }

            float previous = 0f;
            for (float angle = FallAngleSearchStep; angle <= _maximumFallAngle + FallAngleSearchStep;
                angle += FallAngleSearchStep)
            {
                float current = Mathf.Min(angle, _maximumFallAngle);
                if (TouchesGround(current, pivot, axis, offsets, groundY))
                {
                    for (int step = 0; step < ContactAngleRefinementSteps; step++)
                    {
                        float middle = (previous + current) * 0.5f;
                        if (TouchesGround(middle, pivot, axis, offsets, groundY))
                        {
                            current = middle;
                        }
                        else
                        {
                            previous = middle;
                        }
                    }

                    return previous;
                }

                previous = current;
            }

            return _maximumFallAngle;
        }

        private void StopTweens()
        {
            _shake?.Kill();
            _fall?.Kill();
            _shake = null;
            _fall = null;
        }
    }
}