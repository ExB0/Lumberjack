using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AI;

namespace Helpers
{
    public enum HelperMoveResult
    {
        Arrived,
        TargetUnavailable,
        PathUnavailable,
        AgentUnavailable,
        Stuck,
        TimedOut,
        Interrupted,
        Busy
    }

    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class HelperMovement : MonoBehaviour
    {
        [SerializeField, Min(0.05f)]
        private float _sampleRadius = 1f;
        [SerializeField, Min(0.01f)]
        private float _arrivalTolerance = 0.1f;
        [SerializeField, Min(0.1f)]
        private float _repathInterval = 0.5f;
        [SerializeField, Min(0.01f)]
        private float _targetMoveThreshold = 0.25f;
        [SerializeField, Min(1f)]
        private float _stuckTimeout = 5f;
        [SerializeField, Min(1f)]
        private float _moveTimeout = 60f;

        private NavMeshAgent _agent;
        private NavMeshPath _path;
        private CancellationTokenSource _disableCancellation;
        private bool _isMoving;
        private int _stopVersion;

        public bool IsMoving => _isMoving;

        private bool AgentReady =>
            _agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _path = new NavMeshPath();
        }

        private void OnEnable()
        {
            _disableCancellation = new CancellationTokenSource();
        }

        private void OnDisable()
        {
            Stop();
            _disableCancellation?.Cancel();
            _disableCancellation?.Dispose();
            _disableCancellation = null;
        }

        public void Stop()
        {
            _stopVersion++;
            StopAgent();
        }

        public async UniTask<HelperMoveResult> MoveToAsync(Transform target, float stoppingDistance,
                                                           CancellationToken cancellationToken,
                                                           Func<bool> canContinue = null)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (_isMoving)
                return HelperMoveResult.Busy;

            if (!isActiveAndEnabled || _disableCancellation == null || !AgentReady)
            {
                return HelperMoveResult.AgentUnavailable;
            }

            if (!IsTargetAvailable(target, canContinue))
                return HelperMoveResult.TargetUnavailable;

            using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken, _disableCancellation.Token);

            CancellationToken token = linked.Token;
            int stopVersion = _stopVersion;
            _isMoving = true;

            try
            {
                _agent.stoppingDistance = Mathf.Max(0f, stoppingDistance);
                _agent.autoBraking = true;

                Vector3 targetPosition = target.position;

                if (!TrySetPath(targetPosition, out Vector3 destination))
                    return HelperMoveResult.PathUnavailable;

                float startedAt = Time.time;
                float lastProgressAt = startedAt;
                float nextRepathAt = startedAt + _repathInterval;
                Vector3 lastProgressPosition = transform.position;

                while (true)
                {
                    await UniTask.Delay(100, cancellationToken: token);

                    if (_stopVersion != stopVersion)
                        return HelperMoveResult.Interrupted;

                    if (!AgentReady)
                        return HelperMoveResult.AgentUnavailable;

                    if (!IsTargetAvailable(target, canContinue))
                        return HelperMoveResult.TargetUnavailable;

                    float now = Time.time;

                    if (now - startedAt >= _moveTimeout)
                        return HelperMoveResult.TimedOut;

                    if (now >= nextRepathAt)
                    {
                        nextRepathAt = now + _repathInterval;

                        float threshold = _targetMoveThreshold * _targetMoveThreshold;

                        if (_agent.isPathStale ||
                            (target.position - targetPosition).sqrMagnitude > threshold)
                        {
                            targetPosition = target.position;

                            if (!TrySetPath(targetPosition, out destination))
                                return HelperMoveResult.PathUnavailable;

                            continue;
                        }
                    }

                    if (_agent.pathPending)
                        continue;

                    if (_agent.pathStatus != NavMeshPathStatus.PathComplete)
                        return HelperMoveResult.PathUnavailable;

                    float arrivalDistance = _agent.stoppingDistance + _arrivalTolerance;

                    Vector3 offset = transform.position - destination;
                    offset.y = 0f;

                    bool atDestination = offset.sqrMagnitude <= arrivalDistance * arrivalDistance;

                    if (atDestination && _agent.remainingDistance <= arrivalDistance)
                    {
                        return HelperMoveResult.Arrived;
                    }

                    if (!_agent.hasPath)
                        return HelperMoveResult.PathUnavailable;

                    if ((transform.position - lastProgressPosition).sqrMagnitude >= 0.0025f)
                    {
                        lastProgressPosition = transform.position;
                        lastProgressAt = now;
                    }
                    else if (now - lastProgressAt >= _stuckTimeout)
                    {
                        return HelperMoveResult.Stuck;
                    }
                }
            }
            finally
            {
                StopAgent();
                _isMoving = false;
            }
        }

        private bool TrySetPath(Vector3 targetPosition, out Vector3 destination)
        {
            destination = default;

            if (!AgentReady)
                return false;

            NavMeshQueryFilter filter =
                new() { agentTypeID = _agent.agentTypeID, areaMask = _agent.areaMask };

            if (!NavMesh.SamplePosition(targetPosition, out NavMeshHit hit, _sampleRadius, filter))
            {
                return false;
            }

            if (!_agent.CalculatePath(hit.position, _path) ||
                _path.status != NavMeshPathStatus.PathComplete)
            {
                return false;
            }

            if (!_agent.SetPath(_path))
                return false;

            destination = hit.position;
            _agent.isStopped = false;
            return true;
        }

        private static bool IsTargetAvailable(Transform target, Func<bool> canContinue)
        {
            return target != null && target.gameObject.activeInHierarchy &&
                   (canContinue == null || canContinue());
        }

        private void StopAgent()
        {
            if (!AgentReady)
                return;

            _agent.isStopped = true;
            _agent.ResetPath();
        }
    }
}
