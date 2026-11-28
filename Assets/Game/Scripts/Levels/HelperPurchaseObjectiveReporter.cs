using Helper;
using Loot;
using Player;
using System.Collections.Generic;
using UnityEngine;

namespace Levels
{
    public sealed class HelperPurchaseObjectiveReporter : MonoBehaviour
    {
        private readonly HashSet<Collector> _collectors = new();

        [SerializeField] private HelperShop _shop;

        [SerializeField] private LevelObjectivesTracker _objectivesTracker;

        private void OnEnable()
        {
            if (_shop != null)
            {
                _shop.PurchaseCommitted += OnPurchaseCommitted;

                foreach (Helper.Helper helper in _shop.PurchasedHelpers)
                {
                    RegisterHelper(helper);
                }
            }
        }

        private void OnDisable()
        {
            if (_shop != null)
            {
                _shop.PurchaseCommitted -= OnPurchaseCommitted;
            }

            if (_objectivesTracker != null)
            {
                foreach (Collector collector in _collectors)
                {
                    _objectivesTracker.UnregisterCollector(collector);
                }
            }

            _collectors.Clear();
        }

        private void RegisterHelper(Helper.Helper helper)
        {
            if (helper == null || helper.Collector == null || _objectivesTracker == null)
            {
                return;
            }

            _collectors.Add(helper.Collector);
            _objectivesTracker.RegisterCollector(helper.Collector);
        }

        private void OnPurchaseCommitted(LootType lootType, Helper.Helper helper)
        {
            RegisterHelper(helper);

            if (_objectivesTracker != null)
            {
                _objectivesTracker.ReportHelperPurchased(lootType);
            }
        }
    }
}
