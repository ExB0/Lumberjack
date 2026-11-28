using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Spawners
{
    public abstract class ComponentPool<T> : MonoBehaviour where T : Component
    {
        [Header("Префаб")]
        [SerializeField] private T _prefab;

        [Header("Пул")]
        [SerializeField, Min(1)] private int _defaultCapacity = 20;
        [SerializeField, Min(1)] private int _maxSize = 100;

        private ObjectPool<T> _pool;
        private readonly List<T> _active = new();

        public IReadOnlyList<T> Active => _active;
        public T Prefab => _prefab;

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

        public void ReleaseAll()
        {
            T[] snapshot = _active.ToArray();
            foreach (T instance in snapshot)
            {
                Release(instance);
            }
        }

        private T CreateInstance()
        {
            T instance = Instantiate(_prefab, transform);
            instance.gameObject.SetActive(false);
            OnCreated(instance);
            return instance;
        }

        protected virtual void OnCreated(T instance) { }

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
    }
}