using System.Collections;
using UnityEngine;

namespace Effects
{
    public class ParticleSpawner : MonoBehaviour
    {
        [SerializeField] private ParticleSystem _prefab;
        [SerializeField] private int _initialSize = 8;
        [SerializeField] private int _maxSize = 32;

        private ParticlePool _pool;

        private void Awake()
        {
            if (_prefab == null)
            {
                Debug.LogError($"{nameof(_prefab)} is not assigned on {name}", this);
                return;
            }

            _pool = new ParticlePool(_prefab, transform, _initialSize, _maxSize);
        }

        private void OnDestroy()
        {
            _pool?.Clear();
            _pool = null;
        }

        public ParticleSystem Play(Vector3 position, Quaternion rotation)
        {
            if (_pool == null)
                return null;

            ParticleSystem instance = _pool.Get();

            if (instance == null)
                return null;

            instance.transform.SetPositionAndRotation(transform.position, rotation);
            instance.Play(true);

            StartCoroutine(ReleaseWhenDone(instance));
            return instance;
        }

        public ParticleSystem Play(Vector3 position) =>
            Play(position, Quaternion.identity);

        public ParticleSystem PlayAttached(Transform parent, Vector3 localPosition)
        {
            if (_pool == null)
                return null;

            ParticleSystem instance = _pool.Get();

            if (instance == null)
                return null;

            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = Quaternion.identity;
            instance.Play(true);

            StartCoroutine(ReleaseWhenDone(instance));
            return instance;
        }

        private IEnumerator ReleaseWhenDone(ParticleSystem instance)
        {
            if (instance == null)
                yield break;

            var main = instance.main;
            float lifetime = main.duration + main.startLifetime.constantMax;

            yield return new WaitForSeconds(lifetime);

            if (instance == null || _pool == null)
                yield break;

            instance.transform.SetParent(transform, false);
            _pool.Release(instance);
        }
    }
}