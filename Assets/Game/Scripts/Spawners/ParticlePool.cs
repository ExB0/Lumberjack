using UnityEngine;
using UnityEngine.Pool;

namespace Spawners
{
    public class ParticlePool
    {
        private readonly ParticleSystem _prefab;
        private readonly Transform _parent;
        private readonly ObjectPool<ParticleSystem> _pool;

        public ParticlePool(ParticleSystem prefab, Transform parent, int initialSize = 8, int maxSize = 32)
        {
            _prefab = prefab;
            _parent = parent;

            _pool = new ObjectPool<ParticleSystem>(
                createFunc: CreateInstance,
                actionOnGet: OnGet,
                actionOnRelease: OnRelease,
                actionOnDestroy: OnDestroyInstance,
                collectionCheck: true,
                defaultCapacity: initialSize,
                maxSize: maxSize);
        }

        public ParticleSystem Get()
        {
            ParticleSystem instance = _pool.Get();

            if (instance == null)
            {
                instance = CreateInstance();
            }

            return instance;
        }

        public void Release(ParticleSystem instance)
        {
            if (instance == null)
            {
                return;
            }

            _pool.Release(instance);
        }

        public void Clear() => 
            _pool.Clear();

        private ParticleSystem CreateInstance()
        {
            ParticleSystem instance = Object.Instantiate(_prefab, _parent);
            instance.gameObject.name = $"{_prefab.name}_Pooled";

            //float scale = instance.transform.localScale.x;
            //scale /= 2;
            //instance.transform.localScale = Vector3.one * scale;
            return instance;
        }

        private void OnGet(ParticleSystem instance)
        {
            if (instance == null)
            {
                return;
            }

            instance.gameObject.SetActive(true);
        }

        private void OnRelease(ParticleSystem instance)
        {
            if (instance == null)
            {
                return;
            }

            instance.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            instance.gameObject.SetActive(false);
        }

        private void OnDestroyInstance(ParticleSystem instance)
        {
            if (instance == null)
            {
                return;
            }

            Object.Destroy(instance.gameObject);
        }
    }
}