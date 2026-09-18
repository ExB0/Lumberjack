using Animations;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnloadingArea;

namespace UI
{
    public class TraderRequirementView : MonoBehaviour
    {
        [SerializeField] private RequirementText _requirementText;

        private IReadOnlyList<TraderRequirement> _requirements;
        private SpawnPointer _spawnPoint;
        private RewardPool _rewardPool;
        private RectTransform _targetUiPoint;
        private Camera _camera;

        private void Awake()
        {
            _spawnPoint = GetComponentInChildren<SpawnPointer>();
            _camera = Camera.main;
        }

        private void Start()
        {
            _requirementText.SetPrice(_requirements);
        }

        public void Bind(IReadOnlyList<TraderRequirement> requirements)
        {
            if (requirements == null)
            {
                Debug.LogError($"[{nameof(UnloadRequirementView)}] requirements is null.", this);
                return;
            }

            _requirements = requirements;

            RefreshText();
        }

        private void RefreshText()
        {
            if (_requirementText == null || _requirements == null)
                return;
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