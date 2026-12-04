using System.Collections.Generic;
using UnityEngine;

namespace Spawners
{
    public class ShardSpawner : MonoBehaviour
    {
        private const float LaunchDirectionThresholdSquared = 0.001f;
        private const int MinimumPoolSize = 1;

        private readonly List<ShardPool> _pools = new();

        [SerializeField] private Shard[] _prefabs;
        [SerializeField]
        [Min(1)]
        private int _minShardCount = 3;
        [SerializeField]
        [Min(1)]
        private int _maxShardCount = 6;
        [SerializeField]
        [Min(0f)]
        private float _horizontalSpeed = 3f;
        [SerializeField]
        [Min(0f)]
        private float _upwardSpeed = 3f;
        [SerializeField]
        [Min(0f)]
        private float _randomSpeed = 1f;
        [SerializeField]
        [Min(0f)]
        private float _lifetime = 3f;
        [SerializeField]
        [Min(MinimumPoolSize)]
        private int _initialSizePerPrefab = 4;
        [SerializeField]
        [Min(MinimumPoolSize)]
        private int _maxSizePerPrefab = 16;

        public void Play(Vector3 position)
        {
            if (!CanPlay())
            {
                return;
            }

            Collider[] sourceColliders = GetComponentsInChildren<Collider>(true);
            int shardCount = GetRandomShardCount();

            for (int i = 0; i < shardCount; i++)
            {
                SpawnShard(position, sourceColliders);
            }
        }

        private void Awake()
        {
            if (!InitializePools())
            {
                enabled = false;
            }
        }

        private void OnDestroy()
        {
            ClearPools();
        }

        private bool InitializePools()
        {
            if (_prefabs == null || _prefabs.Length == 0)
            {
                Debug.LogError("ShardSpawner: Shard prefabs are not assigned.", this);
                return false;
            }

            int initialSize = Mathf.Max(MinimumPoolSize, _initialSizePerPrefab);
            int maxSize = Mathf.Max(initialSize, _maxSizePerPrefab);

            foreach (Shard prefab in _prefabs)
            {
                if (prefab == null)
                {
                    continue;
                }

                _pools.Add(new ShardPool(prefab, transform, initialSize, maxSize));
            }

            if (_pools.Count > 0)
            {
                return true;
            }

            Debug.LogError("ShardSpawner: No valid shard prefabs are assigned.", this);
            return false;
        }

        private void ClearPools()
        {
            foreach (ShardPool pool in _pools)
            {
                pool.Clear();
            }

            _pools.Clear();
        }

        private bool CanPlay()
        {
            return isActiveAndEnabled && _pools.Count > 0;
        }

        private int GetRandomShardCount()
        {
            int minCount = Mathf.Max(1, _minShardCount);
            int maxCount = Mathf.Max(minCount, _maxShardCount);

            return Random.Range(minCount, maxCount + 1);
        }

        private void SpawnShard(Vector3 position, Collider[] sourceColliders)
        {
            ShardPool pool = GetRandomPool();
            Shard shard = pool.Get();

            if (shard == null)
            {
                return;
            }

            shard.transform.SetPositionAndRotation(position, Random.rotation);

            shard.Launch(
                GetLaunchVelocity(),
                _lifetime,
                sourceColliders,
                returnedShard =>
                ReturnShard(pool, returnedShard));
        }

        private ShardPool GetRandomPool()
        {
            int index = Random.Range(0, _pools.Count);

            return _pools[index];
        }

        private Vector3 GetLaunchVelocity()
        {
            Vector2 randomDirection = Random.insideUnitCircle;

            if (randomDirection.sqrMagnitude < LaunchDirectionThresholdSquared)
            {
                randomDirection = Vector2.right;
            }

            Vector3 direction = new Vector3(randomDirection.x, 0f, randomDirection.y).normalized;
            Vector3 velocity = (direction * _horizontalSpeed) + (Vector3.up * _upwardSpeed);

            velocity += new Vector3(
                Random.Range(-_randomSpeed, _randomSpeed),
                Random.Range(0f, _randomSpeed),
                Random.Range(-_randomSpeed, _randomSpeed));

            return velocity;
        }

        private void ReturnShard(ShardPool pool, Shard shard)
        {
            if (this != null)
            {
                pool.Release(shard);
            }
            else if (shard != null)
            {
                Destroy(shard.gameObject);
            }
        }
    }
}