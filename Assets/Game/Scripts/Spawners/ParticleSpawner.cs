using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Effects
{
    public class ParticleSpawner : MonoBehaviour
    {
        [SerializeField]
        private ParticleSystem _prefab;
        [SerializeField]
        private int _initialSize = 8;
        [SerializeField]
        private int _maxSize = 32;

        private ParticlePool _pool;
        private CancellationTokenSource _lifetime;

        private void Awake()
        {
            //if (_prefab == null)
            //{
            //    Debug.LogError("ParticleSpawner: Prefab is not assigned.", this);
            //    enabled = false;
            //    return;
            //}

            _pool = new ParticlePool(_prefab, transform, Mathf.Max(1, _initialSize),
                                     Mathf.Max(1, _maxSize));
        }

        private void OnEnable()
        {
            _lifetime = new CancellationTokenSource();
        }

        private void OnDisable()
        {
            _lifetime?.Cancel();
            _lifetime?.Dispose();
            _lifetime = null;
        }

        private void OnDestroy()
        {
            _pool?.Clear();
            _pool = null;
        }

        public ParticleSystem Play(Vector3 position)
        {
            return Play(position, Quaternion.identity);
        }

        public ParticleSystem PlayAttached(Transform parent, Vector3 localPosition)
        {
            if (!CanPlay() || parent == null)
                return null;

            ParticleSystem instance = _pool.Get();

            if (instance == null)
                return null;

            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = Quaternion.identity;
            instance.Play(true);

            ReturnWhenFinishedAsync(instance, _pool, _lifetime.Token).Forget();

            return instance;
        }

        private ParticleSystem Play(Vector3 position, Quaternion rotation)
        {
            if (!CanPlay())
                return null;

            ParticleSystem instance = _pool.Get();

            if (instance == null)
                return null;

            instance.transform.SetParent(transform, false);
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.Play(true);

            ReturnWhenFinishedAsync(instance, _pool, _lifetime.Token).Forget();

            return instance;
        }

        private bool CanPlay()
        {
            return isActiveAndEnabled && _pool != null && _lifetime != null;
        }

        private async UniTask ReturnWhenFinishedAsync(ParticleSystem instance, ParticlePool pool,
                                                      CancellationToken token)
        {
            try
            {
                while (instance != null && instance.gameObject.activeInHierarchy &&
                       instance.IsAlive(true))
                {
                    await UniTask.Delay(100, cancellationToken: token);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
            finally
            {
                if (instance != null)
                {
                    if (this != null && _pool == pool)
                    {
                        instance.transform.SetParent(transform, false);
                        pool.Release(instance);
                    }
                    else
                    {
                        Destroy(instance.gameObject);
                    }
                }
            }
        }
    }
}