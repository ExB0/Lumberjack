using System;
using UnityEngine;
using UnityEngine.AI;

namespace Helper
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class HelperMovement : MonoBehaviour
    {
        private const float MinimumDistance = 0.01f;
        private const float MinimumInterval = 0.1f;
        private const float MinimumTimeout = 1f;

        [Header("Path")]
        [SerializeField, Min(MinimumDistance)] private float _sampleRadius = 1f;
        [SerializeField, Min(MinimumDistance)] private float _arrivalTolerance = 0.1f;

        [Header("Repath")]
        [SerializeField, Min(MinimumInterval)] private float _repathInterval = 0.5f;
        [SerializeField, Min(MinimumDistance)] private float _targetMoveThreshold = 0.25f;

        [Header("Movement Check")]
        [SerializeField, Min(MinimumDistance)] private float _progressDistance = 0.05f;
        [SerializeField, Min(MinimumTimeout)] private float _stuckTimeout = 5f;
        [SerializeField, Min(MinimumTimeout)] private float _moveTimeout = 60f;

        private NavMeshAgent _agent;
        private NavMeshPath _path;

        private Transform _targetPoint;
        private Func<bool> _canContinue;
        private Action<HelperMoveResult> _onCompleted;

        private Vector3 _destination;
        private Vector3 _targetPosition;
        private Vector3 _lastProgressPosition;

        private float _startedTime;
        private float _lastProgressTime;
        private float _nextRepathTime;

        private bool _isMoving;

        public bool IsMoving => _isMoving;

        private bool AgentReady =>
            _agent != null &&
            _agent.isActiveAndEnabled &&
            _agent.isOnNavMesh;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _path = new NavMeshPath();
        }

        private void OnDisable()
        {
            Stop();
        }

        private void Update()
        {
            if (!_isMoving)
            {
                return;
            }

            if (!AgentReady)
            {
                CompleteMovement(
                    HelperMoveResult.AgentUnavailable);

                return;
            }

            if (!IsTargetAvailable())
            {
                CompleteMovement(
                    HelperMoveResult.TargetUnavailable);

                return;
            }

            float currentTime = Time.time;

            if (currentTime - _startedTime >= _moveTimeout)
            {
                CompleteMovement(
                    HelperMoveResult.TimedOut);

                return;
            }

            if (currentTime >= _nextRepathTime)
            {
                UpdatePath(currentTime);

                if (!_isMoving)
                {
                    return;
                }
            }

            if (_agent.pathPending)
            {
                return;
            }

            if (_agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                CompleteMovement(
                    HelperMoveResult.PathUnavailable);

                return;
            }

            if (HasReachedDestination())
            {
                CompleteMovement(
                    HelperMoveResult.Arrived);

                return;
            }

            if (!_agent.hasPath)
            {
                CompleteMovement(
                    HelperMoveResult.PathUnavailable);

                return;
            }

            CheckMovementProgress(currentTime);
        }

        public void MoveTo(
            Transform targetPoint,
            float stoppingDistance,
            Func<bool> canContinue,
            Action<HelperMoveResult> onCompleted)
        {
            if (_isMoving)
            {
                onCompleted?.Invoke(
                    HelperMoveResult.Busy);

                return;
            }

            if (!isActiveAndEnabled || !AgentReady)
            {
                onCompleted?.Invoke(
                    HelperMoveResult.AgentUnavailable);

                return;
            }

            if (targetPoint == null ||
                !targetPoint.gameObject.activeInHierarchy ||
                (canContinue != null && !canContinue()))
            {
                onCompleted?.Invoke(
                    HelperMoveResult.TargetUnavailable);

                return;
            }

            _targetPoint = targetPoint;
            _canContinue = canContinue;
            _onCompleted = onCompleted;

            _agent.stoppingDistance =
                Mathf.Max(0f, stoppingDistance);

            _agent.autoBraking = true;

            _targetPosition = targetPoint.position;

            if (!TrySetPath(
                    _targetPosition,
                    out _destination))
            {
                ClearMovement();

                onCompleted?.Invoke(
                    HelperMoveResult.PathUnavailable);

                return;
            }

            float currentTime = Time.time;

            _startedTime = currentTime;
            _lastProgressTime = currentTime;
            _nextRepathTime =
                currentTime + _repathInterval;

            _lastProgressPosition =
                transform.position;

            _isMoving = true;
        }

        public void Stop()
        {
            if (!_isMoving)
            {
                StopAgent();
                return;
            }

            CompleteMovement(
                HelperMoveResult.Interrupted);
        }

        private void UpdatePath(float currentTime)
        {
            _nextRepathTime =
                currentTime + _repathInterval;

            float thresholdSquared =
                _targetMoveThreshold *
                _targetMoveThreshold;

            bool targetMoved =
                (_targetPoint.position -
                 _targetPosition).sqrMagnitude >
                thresholdSquared;

            if (!_agent.isPathStale && !targetMoved)
            {
                return;
            }

                _targetPosition =
                _targetPoint.position;

            if (!TrySetPath(
                    _targetPosition,
                    out _destination))
            {
                CompleteMovement(
                    HelperMoveResult.PathUnavailable);
            }
        }

        private void CheckMovementProgress(
            float currentTime)
        {
            float progressDistanceSquared =
                _progressDistance *
                _progressDistance;

            float movedDistanceSquared =
                (transform.position -
                 _lastProgressPosition).sqrMagnitude;

            if (movedDistanceSquared >=
                progressDistanceSquared)
            {
                _lastProgressPosition =
                    transform.position;

                _lastProgressTime =
                    currentTime;

                return;
            }

            if (currentTime - _lastProgressTime <
                _stuckTimeout)
            {
                return;
            }

            CompleteMovement(
                HelperMoveResult.Stuck);
        }

        private bool HasReachedDestination()
        {
            float arrivalDistance =
                _agent.stoppingDistance +
                _arrivalTolerance;

            Vector3 offset =
                transform.position -
                _destination;

            offset.y = 0f;

            bool isNearDestination =
                offset.sqrMagnitude <=
                arrivalDistance * arrivalDistance;

            return isNearDestination &&
                   _agent.remainingDistance <=
                   arrivalDistance;
        }

        private bool TrySetPath(
            Vector3 targetPosition,
            out Vector3 destination)
        {
            destination = default;

            if (!AgentReady)
            {
                return false;
            }

            NavMeshQueryFilter filter =
                new NavMeshQueryFilter
                {
                    agentTypeID = _agent.agentTypeID,
                    areaMask = _agent.areaMask
                };

            bool positionFound =
                NavMesh.SamplePosition(
                    targetPosition,
                    out NavMeshHit hit,
                    _sampleRadius,
                    filter);

            if (!positionFound)
            {
                return false;
            }

            bool pathCalculated =
                _agent.CalculatePath(
                    hit.position,
                    _path);

            if (!pathCalculated ||
                _path.status !=
                NavMeshPathStatus.PathComplete)
            {
                return false;
            }

            if (!_agent.SetPath(_path))
            {
                return false;
            }

            destination = hit.position;

            _agent.isStopped = false;

            return true;
        }

        private bool IsTargetAvailable()
        {
            if (_targetPoint == null ||
                !_targetPoint.gameObject.activeInHierarchy)
            {
                return false;
            }

            return _canContinue == null ||
                   _canContinue();
        }

        private void CompleteMovement(
            HelperMoveResult result)
        {
            Action<HelperMoveResult> onCompleted =
                _onCompleted;

            StopAgent();
            ClearMovement();

            onCompleted?.Invoke(result);
        }

        private void ClearMovement()
        {
            _isMoving = false;

            _targetPoint = null;
            _canContinue = null;
            _onCompleted = null;
        }

        private void StopAgent()
        {
            if (!AgentReady)
            {
                return;
            }

            _agent.isStopped = true;
            _agent.ResetPath();
        }
    }
}
