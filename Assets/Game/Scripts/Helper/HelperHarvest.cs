using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameResources;
using Loot;
using Player.Toolkit;
using UnityEngine;
using UnityEngine.AI;

namespace Helper
{
    internal sealed class HelperHarvest
    {
        private const float DirectionThresholdSquared = 0.001f;
        private const int PollingDelayMilliseconds = 100;

        private readonly NavMeshAgent _agent;
        private readonly ResourceToolSelector _toolSelector;
        private readonly Action<HelperState> _setState;
        private float _lastHitTime;

        public HelperHarvest(NavMeshAgent agent, ResourceToolSelector toolSelector, Action<HelperState> setState)
        {
            _agent = agent;
            _toolSelector = toolSelector;
            _setState = setState;
        }

        public async UniTask<bool> HarvestAsync(
            Resource resource,
            LootType type,
            float hitTimeout,
            CancellationToken token)
        {
            _lastHitTime = Time.time;

            if (_toolSelector == null || !_toolSelector.ShowFor(type))
            {
                Debug.LogWarning($"{nameof(Helper)}: no tool configured for {type}.", _agent);
                return false;
            }

            bool restoreUpdateRotation = _agent.updateRotation;

            _agent.updateRotation = false;

            FaceTargetResource(resource);
            _setState(HelperState.Harvesting);

            try
            {
                while (resource != null && resource.IsAvailable)
                {
                    token.ThrowIfCancellationRequested();

                    if (Time.time - _lastHitTime > hitTimeout)
                    {
                        Debug.LogWarning(
                            "Helper: no animation hit applied to the target resource during harvest.",
                            _agent);

                        return false;
                    }

                    await UniTask.Delay(PollingDelayMilliseconds, cancellationToken: token);
                }

                return true;
            }
            finally
            {
                if (_agent != null)
                {
                    _agent.updateRotation = restoreUpdateRotation;
                }

                if (_toolSelector != null)
                {
                    _toolSelector.Hide();
                }

                _setState(HelperState.Idle);
            }
        }

        public void Hit(Resource resource, float range, int damage)
        {
            Vector3 offset = resource.transform.position - _agent.transform.position;

            if (offset.sqrMagnitude > range * range)
            {
                return;
            }

            FaceTargetResource(resource);

            _lastHitTime = Time.time;
            resource.TakeDamage(damage);
        }

        private void FaceTargetResource(Resource resource)
        {
            if (resource == null)
            {
                return;
            }

            Vector3 direction = resource.transform.position - _agent.transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude <= DirectionThresholdSquared)
            {
                return;
            }

            _agent.transform.rotation = Quaternion.LookRotation(direction);
        }
    }
}