using UnityEngine;
using UnityEngine.Pool;

namespace Spawners
{
    public class ShardPool
    {
        private readonly Shard _prefab;
        private readonly Transform _parent;
        private readonly ObjectPool<Shard> _pool;

        public ShardPool(Shard prefab, Transform parent, int initialSize = 4, int maxSize = 16)
        {
            _prefab = prefab;
            _parent = parent;
            _pool = new ObjectPool<Shard>(
                CreateInstance,
                OnGet,
                OnRelease,
                OnDestroyInstance,
                collectionCheck: true,
                defaultCapacity: initialSize,
                maxSize: maxSize);
        }

        public Shard Get() =>
            _pool.Get();

        public void Release(Shard shard)
        {
            if (shard != null)
            {
                _pool.Release(shard);
            }
        }

        public void Clear() =>
            _pool.Clear();

        private Shard CreateInstance()
        {
            Shard instance = Object.Instantiate(_prefab, _parent);
            instance.gameObject.name = $"{_prefab.name}_Pooled";
            instance.gameObject.SetActive(false);
            return instance;
        }

        private void OnGet(Shard shard)
        {
            shard.transform.SetParent(null, true);
            shard.gameObject.SetActive(true);
        }

        private void OnRelease(Shard shard)
        {
            shard.ResetForPool();
            shard.transform.SetParent(_parent, false);
            shard.gameObject.SetActive(false);
        }

        private void OnDestroyInstance(Shard shard)
        {
            if (shard != null)
            {
                Object.Destroy(shard.gameObject);
            }
        }
    }
}