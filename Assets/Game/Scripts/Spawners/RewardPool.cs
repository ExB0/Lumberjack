using Animations;
using System;
using UnityEngine;
using UnityEngine.Pool;
using UI;

namespace Spawners
{
    public class RewardPool : MonoBehaviour
    {
        [Header("Prefab (UI!)")]
        [SerializeField] private TraderRewardFlyer _rewardPrefab;

        [SerializeField] private Canvas _canvas;

        [Header("Parent for spawned rewards (Canvas!)")]
        [SerializeField] private PunchScaleOnTarget _container;

        [Header("Pool Settings")]
        [SerializeField] private int _defaultCapacity = 10;

        [SerializeField] private int _maxSize = 50;

        [SerializeField] private bool _collectionCheck = true;

        private ObjectPool<TraderRewardFlyer> _pool;
        private RectTransform _containerRect;
        private Camera _uiCamera;

        private void Awake()
        {
            if (_rewardPrefab == null)
            {
                Debug.LogError("[RewardPool] _rewardPrefab не задан.");
                return;
            }

            if (_canvas == null)
            {
                Debug.LogError("[RewardPool] _canvas не задан.");
                return;
            }

            if (_container == null)
            {
                Debug.LogError("[RewardPool] _container не задан.");
                return;
            }
            if (_container.TryGetComponent(out RectTransform rectTransform))
            {
                _containerRect = rectTransform;
            }
            
            _uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;

            CreatePool();
        }

        private void OnDestroy()
        {
            _pool?.Dispose();
            _pool = null;
        }

        public TraderRewardFlyer Spawn(Vector3 startWorld, Camera worldCamera, Action onComplete)
        {
            if (ValidateSpawnDependencies(worldCamera) == false)
            {
                return null;
            }

            if (TryWorldToContainer(startWorld, worldCamera, out Vector2 startPosition) == false)
            {
                return null;
            }

            Vector2 targetPosition = GetTargetPosition(_containerRect);

            TraderRewardFlyer flyer = _pool.Get();
            RectTransform flyerRect = flyer.RectTransform;

            flyerRect.SetParent(_containerRect, false);

            flyer.Play(startPosition, targetPosition, () =>
            {
                onComplete.Invoke();
                _pool.Release(flyer);
                _container.Play();
            });

            return flyer;
        }

        public void Clear()
        {
            _pool?.Clear();
        }

        private void CreatePool()
        {
            _pool = new ObjectPool<TraderRewardFlyer>(
                CreatePooledItem,
                OnTakeFromPool,
                OnReturnedToPool,
                OnDestroyPoolObject,
                _collectionCheck,
                _defaultCapacity,
                _maxSize);
        }

        private TraderRewardFlyer CreatePooledItem()
        {
            TraderRewardFlyer flyer = Instantiate(_rewardPrefab, _containerRect);
            flyer.gameObject.SetActive(false);
            return flyer;
        }

        private bool ValidateSpawnDependencies(Camera worldCamera)
        {
            if (_pool == null)
            {
                Debug.LogError("[RewardPool] Pool не инициализирован.");
                return false;
            }

            if (worldCamera == null)
            {
                Debug.LogError("[RewardPool] World Camera не задана.");
                return false;
            }

            if (_containerRect == null)
            {
                Debug.LogError("[RewardPool] Container не задан.");
                return false;
            }

            return true;
        }

        private bool TryWorldToContainer(Vector3 worldPosition, Camera worldCamera, out Vector2 localPosition)
        {
            localPosition = default;

            Vector3 screenPosition = worldCamera.WorldToScreenPoint(worldPosition);
            if (screenPosition.z < 0f)
            {
                return false;
            }

            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_containerRect, screenPosition, _uiCamera, out localPosition);
        }

        private Vector2 GetTargetPosition(RectTransform target)
        {
            if (target.parent == _containerRect)
            {
                return target.anchoredPosition;
            }

            Vector3 targetWorldPosition = target.TransformPoint(target.rect.center);
            Vector2 targetScreenPosition = RectTransformUtility.WorldToScreenPoint(_uiCamera, targetWorldPosition);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _containerRect,
                targetScreenPosition,
                _uiCamera,
                out Vector2 targetPosition);

            return targetPosition;
        }

        private void OnTakeFromPool(TraderRewardFlyer flyer)
        {
            flyer.gameObject.SetActive(true);
        }

        private void OnReturnedToPool(TraderRewardFlyer flyer)
        {
            flyer.gameObject.SetActive(false);
        }

        private void OnDestroyPoolObject(TraderRewardFlyer flyer)
        {
            if (flyer != null)
            {
                Destroy(flyer.gameObject);
            }
        }
    }
}