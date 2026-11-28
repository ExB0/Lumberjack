
using System.Collections.Generic;
using UnityEngine;
using Butterfly;

namespace Player
{
    [RequireComponent(typeof(Collider))]
    public class ButterflyCatcher : MonoBehaviour
    {
        private const float MinimumReachDistance = 0.001f;

        [Header("Character")]
        [SerializeField] private Transform _characterRoot;
        [SerializeField] private Transform _rightHandTarget;

        [Header("Detection")]
        [SerializeField] private float _reachStartDistance = 4f;
        [SerializeField] private float _catchDistance = 0.35f;

        [Header("Reach")]
        [SerializeField] private float _maxReachHeight = 2f;
        [SerializeField] private float _handMoveSpeed = 8f;
        [SerializeField] private float _handReturnSpeed = 6f;

        [Header("Catch")]
        [SerializeField] private bool _destroyOnCatch = true;
        [SerializeField] private float _catchDelay = 0.15f;

        private readonly List<Transform> _butterfliesInRange = new();

        private Transform _currentButterfly;
        private Vector3 _handHomeLocalPosition;
        private float _catchTimer;
        private bool _initialized;

        public Transform CurrentButterfly => _currentButterfly;

        private void Start()
        {
            if (_characterRoot == null || _rightHandTarget == null)
            {
                Debug.LogError("ButterflyCatcher: не назначены ссылки.", this);
                enabled = false;
                return;
            }

            _handHomeLocalPosition =
                _characterRoot.InverseTransformPoint(_rightHandTarget.position);

            _initialized = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            ButterflyFlight butterfly = other.GetComponentInParent<ButterflyFlight>();

            if (butterfly == null)
            {
                return;
            }

            Transform target = butterfly.transform;

            if (!_butterfliesInRange.Contains(target))
            {
                _butterfliesInRange.Add(target);
            }

            _currentButterfly = FindClosestButterfly();

            Debug.Log("Бабочка обнаружена: " + target.name);
        }

        private void OnTriggerExit(Collider other)
        {
            ButterflyFlight butterfly = other.GetComponentInParent<ButterflyFlight>();

            if (butterfly == null)
            {
                return;
            }

            Transform target = butterfly.transform;

            _butterfliesInRange.Remove(target);

            if (_currentButterfly == target)
            {
                _currentButterfly = FindClosestButterfly();
                _catchTimer = 0f;
            }
        }

        private void Update()
        {
            if (!_initialized)
            {
                return;
            }

            if (_currentButterfly == null ||
                !_currentButterfly.gameObject.activeInHierarchy)
            {
                _currentButterfly = FindClosestButterfly();
            }

            if (_currentButterfly != null)
            {
                ReachTowardButterfly(_currentButterfly);
            }
            else
                ReturnHandHome();
        }

        private Transform FindClosestButterfly()
        {
            Transform closest = null;
            float closestDistance = float.MaxValue;

            for (int i = _butterfliesInRange.Count - 1; i >= 0; i--)
            {
                Transform butterfly = _butterfliesInRange[i];

                if (butterfly == null || !butterfly.gameObject.activeInHierarchy)
                {
                    _butterfliesInRange.RemoveAt(i);
                    continue;
                }

                float distance = (
                    butterfly.position - _characterRoot.position
                ).sqrMagnitude;

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closest = butterfly;
                }
            }

            return closest;
        }

        private void ReachTowardButterfly(Transform butterfly)
        {
            Vector3 handHomeWorld =
                _characterRoot.TransformPoint(_handHomeLocalPosition);

            float distance = Vector3.Distance(
                _characterRoot.position,
                butterfly.position
            );

            float closeness = 1f - Mathf.Clamp01(
                distance / Mathf.Max(MinimumReachDistance, _reachStartDistance)
            );

            Vector3 reachPosition = butterfly.position;

            reachPosition.y = Mathf.Min(
                butterfly.position.y,
                _characterRoot.position.y + _maxReachHeight
            );

            Vector3 desiredPosition = Vector3.Lerp(
                handHomeWorld,
                reachPosition,
                closeness
            );

            _rightHandTarget.position = Vector3.Lerp(
                _rightHandTarget.position,
                desiredPosition,
                1f - Mathf.Exp(-_handMoveSpeed * Time.deltaTime)
            );

            float handDistance = Vector3.Distance(
                _rightHandTarget.position,
                butterfly.position
            );

            if (handDistance <= _catchDistance)
            {
                _catchTimer += Time.deltaTime;

                if (_catchTimer >= _catchDelay)
                {
                    Catch(butterfly);
                }
            }
            else
            {
                _catchTimer = 0f;
            }
        }

        private void ReturnHandHome()
        {
            Vector3 homePosition =
                _characterRoot.TransformPoint(_handHomeLocalPosition);

            _rightHandTarget.position = Vector3.Lerp(
                _rightHandTarget.position,
                homePosition,
                1f - Mathf.Exp(-_handReturnSpeed * Time.deltaTime)
            );

            _catchTimer = 0f;
        }

        private void Catch(Transform butterfly)
        {
            _butterfliesInRange.Remove(butterfly);

            if (_currentButterfly == butterfly)
            {
                _currentButterfly = FindClosestButterfly();
            }

            _catchTimer = 0f;

            if (_destroyOnCatch)
            {
                Destroy(butterfly.gameObject);
            }
            else
                butterfly.gameObject.SetActive(false);
        }
    }
}
