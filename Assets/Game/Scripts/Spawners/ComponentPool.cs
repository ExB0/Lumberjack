using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Spawners
{
    public abstract class ComponentPool<T> : MonoBehaviour
        where T : Component
    {
        private readonly List<T> _active = new();

        [SerializeField] private T _prefab;
        [SerializeField]
        [Min(1)]
        private int _defaultCapacity = 20;
        [SerializeField]
        [Min(1)]
        private int _maxSize = 100;

        private ObjectPool<T> _pool;

        public T Get()
        {
            T instance = _pool.Get();
            _active.Add(instance);
            return instance;
        }

        public void Release(T instance)
        {
            if (instance == null)
            {
                return;
            }

            _active.Remove(instance);
            _pool.Release(instance);
        }

        protected virtual void Awake()
        {
            if (_prefab == null)
            {
                Debug.LogError($"{GetType().Name}: не назначен префаб.", this);
                enabled = false;

                return;
            }

            _pool = new ObjectPool<T>(
                createFunc: CreateInstance,
                actionOnGet: OnGet,
                actionOnRelease: OnRelease,
                actionOnDestroy: OnDestroyInstance,
                collectionCheck: false,
                defaultCapacity: _defaultCapacity,
                maxSize: _maxSize);
        }

        protected virtual void OnCreated(T instance)
        {
        }

        protected virtual void OnGet(T instance)
        {
            instance.gameObject.SetActive(true);
        }

        protected virtual void OnRelease(T instance)
        {
            instance.gameObject.SetActive(false);
            instance.transform.SetParent(transform, false);
        }

        protected virtual void OnDestroyInstance(T instance)
        {
            if (instance != null)
            {
                Destroy(instance.gameObject);
            }
        }

        private void OnDestroy()
        {
            foreach (T instance in _active)
            {
                if (instance != null)
                {
                    Destroy(instance.gameObject);
                }
            }

            _active.Clear();
        }

        private T CreateInstance()
        {
            T instance = Instantiate(_prefab, transform);
            instance.gameObject.SetActive(false);
            OnCreated(instance);
            return instance;
        }
    }
}