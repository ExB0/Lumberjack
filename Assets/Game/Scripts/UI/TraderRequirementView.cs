using System;
using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    public class TraderRequirementView : MonoBehaviour
    {
        private SpawnPointer _spawnPoint;
        private RewardPool _rewardPool;
        private RectTransform _targetUiPoint;
        private Camera _camera;

        private void Awake()
        {
            _spawnPoint = GetComponentInChildren<SpawnPointer>();
            _camera = Camera.main;
        }

        public void Bind(List<UnloadingArea.TraderRequirement> requirements)
        {
            // Заглушка — при необходимости расширим.
        }

        public void SetComponents(RectTransform rectTransform, RewardPool rewardPool)
        {
            _targetUiPoint = rectTransform;
            _rewardPool = rewardPool;
        }

        public void OnItemTraded(Action onComplete)
        {
            if (_spawnPoint == null || _targetUiPoint == null || _rewardPool == null)
            {
                Debug.LogWarning("[TraderRequirementView] Не заданы spawnPoint/target/rewardPool.");
                return;
            }

            _rewardPool.Spawn(
                _spawnPoint.transform.position,
                _camera, () =>
                {
                    onComplete?.Invoke();
                });
        }
    }
}