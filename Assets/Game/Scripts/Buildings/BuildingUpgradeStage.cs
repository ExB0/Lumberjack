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
        [SerializeField] private List<UnloadRequirement> _costs = new();
        [SerializeField] private GameObject _prefab;
        [SerializeField] private int _fOV;
        [SerializeField] private float _positionY;

        public IReadOnlyList<UnloadRequirement> Costs => _costs;

        public GameObject Prefab => _prefab;

        public int FOV => _fOV;

        public float PositionY => _positionY;

        public bool CanDeposit(BackpackStacks backpack)
        {
            if (!HasValidContext(backpack))
            {
                return false;
            }

            foreach (var cost in _costs)
            {
                if (IsPending(cost) && GetAvailableFor(backpack, cost) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public bool Deposit(BackpackStacks backpack)
        {
            if (!HasValidContext(backpack))
            {
                return true;
            }

            bool isFullyPaid = true;

            foreach (var cost in _costs)
            {
                if (!IsPending(cost))
                {
                    continue;
                }

                DepositIntoCost(backpack, cost);

                if (!cost.IsComplete)
                {
                    isFullyPaid = false;
                }
            }

            return isFullyPaid;
        }

        private static bool IsPending(UnloadRequirement cost) => cost != null && !cost.IsComplete;

        private static int GetAvailableFor(BackpackStacks backpack, UnloadRequirement cost) =>
            LootSpend.GetAvailableAmount(backpack, cost.LootType);

        private static void DepositIntoCost(BackpackStacks backpack, UnloadRequirement cost)
        {
            int available = GetAvailableFor(backpack, cost);

            if (available <= 0)
            {
                return;
            }

            int amountToSpend = Mathf.Min(available, cost.Remaining);

            if (LootSpend.TrySpend(backpack, cost.LootType, amountToSpend))
            {
                cost.AddUnloaded(amountToSpend);
            }
        }

        private bool HasValidContext(BackpackStacks backpack) => _costs != null && backpack != null;
    }
}