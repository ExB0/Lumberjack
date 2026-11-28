using System;
using System.Collections.Generic;
using Player;
using UnityEngine;
using UnloadingArea;

namespace Buildings
{
    [Serializable]
    public sealed class BuildingUpgradeStage
    {
        [Tooltip("Список ресурсов, которыми оплачивается этот уровень.")]
        [SerializeField] private List<UnloadRequirement> _costs = new List<UnloadRequirement>();

        [Tooltip("Префаб здания после этого улучшения. Пусто — визуал остаётся прежним.")]
        [SerializeField] private GameObject _prefab;

        [SerializeField] private int _fOV;
        [SerializeField] private float _positionY;

        public IReadOnlyList<UnloadRequirement> Costs => _costs;
        public GameObject Prefab => _prefab;
        public int FOV => _fOV;
        public float PositionY => _positionY;

        /// <summary>
        /// Проверяет, есть ли у игрока в рюкзаке ХОТЯ БЫ ЧАСТЬ нужных ресурсов.
        /// </summary>
        public bool CanDeposit(BackpackStacks backpack)
        {
            if (_costs == null || backpack == null)
            {
                return false;
            }

            foreach (var cost in _costs)
            {
                if (cost == null || cost.IsComplete)
                {
                    continue;
                }

                // Если у игрока есть хоть сколько-то этого ресурса
                if (LootSpend.GetAvailableAmount(backpack, cost.LootType) > 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Забирает из рюкзака все возможные ресурсы для этого уровня.
        /// Возвращает true, если ресурсов набралось на ПОЛНОЕ улучшение.
        /// </summary>
        public bool Deposit(BackpackStacks backpack)
        {
            if (_costs == null || backpack == null)
            {
                return true;
            }

            bool isFullyPaid = true;

            foreach (var cost in _costs)
            {
                if (cost == null || cost.IsComplete)
                {
                    continue;
                }

                int available = LootSpend.GetAvailableAmount(backpack, cost.LootType);
                if (available > 0)
                {
                    // Берем минимум: либо сколько есть, либо сколько осталось до полного закрытия
                    int amountToSpend = Mathf.Min(available, cost.Remaining);

                    if (LootSpend.TrySpend(backpack, cost.LootType, amountToSpend))
                    {
                        cost.AddUnloaded(amountToSpend);
                    }
                }

                // Если после внесения ресурс все еще не собран полностью - копилка не полна
                if (!cost.IsComplete)
                {
                    isFullyPaid = false;
                }
            }

            return isFullyPaid;
        }
    }
}