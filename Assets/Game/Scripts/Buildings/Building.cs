using System;
using SaveSystem;
using UnityEngine;

namespace Buildings
{
    public class Building : MonoBehaviour
    {
        [SerializeField] private string _buildingId;
        [SerializeField] private BuildingDefinition _definition;

        [Header("Визуал")]
        [SerializeField] private GameObject _unbuiltVisual;
        [SerializeField] private GameObject _builtVisual;

        private int _contributedAmount;
        private bool _isBuilt;

        public bool IsBuilt => _isBuilt;
        public BuildingDefinition Definition => _definition;
        
        public event Action OnBuilt;

        private void Start()
        {
            if (string.IsNullOrEmpty(_buildingId))
                Debug.LogError($"{name}: не задан _buildingId — сохранение не будет работать");

            if (SaveManager.Instance != null && BuildingSaveService.IsBuilt(_buildingId))
            {
                _isBuilt = true;
                SetVisual(built: true);
            }
            else
            {
                SetVisual(built: false);
            }
        }
        
        public void Contribute(int amount)
        {
            if (_isBuilt) return;

            _contributedAmount += amount;

            if (_contributedAmount >= _definition.RequiredAmount)
                Complete();
        }

        private void Complete()
        {
            if (_isBuilt) return;

            _isBuilt = true;
            SetVisual(built: true);
            BuildingSaveService.MarkBuilt(_buildingId);

            OnBuilt?.Invoke();
        }

        private void SetVisual(bool built)
        {
            if (_unbuiltVisual != null) _unbuiltVisual.SetActive(!built);
            if (_builtVisual != null) _builtVisual.SetActive(built);
        }
    }
}
