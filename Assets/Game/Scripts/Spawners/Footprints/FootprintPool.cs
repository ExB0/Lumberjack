using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Spawners.Footprints
{
    public sealed class FootprintPool : MonoBehaviour
    {
        private readonly HashSet<Footprint> _active = new();

        [SerializeField]
        [Min(0.01f)]
        private float _lifetime = 8f;
        [SerializeField]
        [Min(1)]
        private int _initialSize = 16;
        [SerializeField]
        [Min(1)]
        private int _maxSize = 64;

        private ObjectPool<Footprint> _pool;

        public void Spawn(Sprite sprite, Vector3 position, Quaternion rotation, float scale, Color color)
        {
            if (!isActiveAndEnabled || _pool == null || sprite == null)
            {
                return;
            }

            Footprint footprint = _pool.Get();

            _active.Add(footprint);
            footprint.Show(sprite, position, rotation, scale, color, _lifetime);
        }

        private static void OnGet(Footprint footprint) => footprint.gameObject.SetActive(true);

        private static void OnRelease(Footprint footprint)
        {
            if (footprint != null)
            {
                footprint.ResetForPool();
            }
        }

        private static void OnDestroyFootprint(Footprint footprint)
        {
            if (footprint != null)
            {
                Destroy(footprint.gameObject);
            }
        }

        private void Awake()
        {
            int capacity = Mathf.Max(1, _initialSize);
            _pool = new ObjectPool<Footprint>(
                CreateFootprint,
                OnGet,
                OnRelease,
                OnDestroyFootprint,
                collectionCheck: true,
                defaultCapacity: capacity,
                maxSize: Mathf.Max(capacity, _maxSize));
        }

        private void OnDisable()
        {
            if (_pool == null)
            {
                return;
            }

            var activeSnapshot = new List<Footprint>(_active);
            foreach (Footprint footprint in activeSnapshot)
            {
                Return(footprint);
            }
        }

        private void OnDestroy()
        {
            if (_pool != null)
            {
                var activeSnapshot = new List<Footprint>(_active);
                foreach (Footprint footprint in activeSnapshot)
                {
                    Return(footprint);
                }
            }

            _pool?.Clear();
            _pool = null;
        }

        private void Return(Footprint footprint)
        {
            if (footprint == null || !_active.Remove(footprint) || _pool == null)
            {
                return;
            }

            _pool.Release(footprint);
        }

        private Footprint CreateFootprint()
        {
            var instance = new GameObject("Pooled Footprint");
            instance.transform.SetParent(transform, false);
            instance.layer = gameObject.layer;
            var renderer = instance.AddComponent<SpriteRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var footprint = instance.AddComponent<Footprint>();
            footprint.SetPoolReturnCallback(Return);
            instance.SetActive(false);

            return footprint;
        }
    }
}