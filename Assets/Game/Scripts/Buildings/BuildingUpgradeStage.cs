using System;
using UnityEngine;
using Loot;

namespace Buildings
{
    [Serializable]
    public sealed class BuildingUpgradeStage
    {
        [Tooltip("Ресурс, которым оплачивается этот уровень.")]
        [SerializeField] private LootType _lootType = LootType.Wood;

        [Tooltip("Сколько единиц ресурса нужно на этот уровень.")]
        [SerializeField, Min(1)] private int _amount = 10;

        [Tooltip("Префаб здания после этого улучшения. Пусто — визуал остаётся прежним.")]
        [SerializeField] private GameObject _prefab;

        [SerializeField] private int _fOV;
        [SerializeField] private float _positionY;

        public LootType LootType => _lootType;

        public int Amount => Mathf.Max(1, _amount);

        public GameObject Prefab => _prefab;

        public int FOV => _fOV;

        public float PositionY => _positionY;
    }
}
