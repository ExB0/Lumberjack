using System;
using System.Collections.Generic;

using UnityEngine;

using YG;

using Levels;
using Player;

namespace Helpers
{
    public enum HelperUpgradeType
    {
        Speed,
        Backpack,
        Damage
    }

    public sealed class HelperUpgrades : MonoBehaviour
    {
        [Header("Scene")]
        [SerializeField] private PlayerWallet _wallet;
        [SerializeField] private LevelCompletionTracker _levelTracker;

        [Header("Initial stats")]
        [SerializeField, Min(0.1f)] private float _baseSpeed = 3.5f;
        [SerializeField, Min(1)] private int _baseCapacity = 10;
        [SerializeField, Min(1)] private int _baseDamage = 1;

        [Header("Increase per level")]
        [SerializeField, Min(0.01f)] private float _speedPerLevel = 0.5f;
        [SerializeField, Min(1)] private int _capacityPerLevel = 1;
        [SerializeField, Min(1)] private int _damagePerLevel = 1;

        [Header("First upgrade price")]
        [SerializeField, Min(1)] private int _speedPrice = 50;
        [SerializeField, Min(1)] private int _backpackPrice = 75;
        [SerializeField, Min(1)] private int _damagePrice = 100;

        [SerializeField, Min(1)] private int _maximumLevel = 10;

        // Только состояние текущего экземпляра сцены.
        // Эти поля не сериализуются и не попадают в сохранение.
        private readonly int[] _levels = new int[3];
        private readonly HashSet<Helper> _helpers = new();

        private bool _isBuying;

        public event Action Changed;

        public bool IsConfigured =>
            _wallet != null && _levelTracker != null;

        public int MaximumLevel => Mathf.Max(1, _maximumLevel);

        public float Speed =>
            Mathf.Max(0.1f, _baseSpeed) +
            GetLevel(HelperUpgradeType.Speed) *
            Mathf.Max(0.01f, _speedPerLevel);

        public int Capacity => CalculateIntStat(
            _baseCapacity,
            _capacityPerLevel,
            GetLevel(HelperUpgradeType.Backpack));

        public int Damage => CalculateIntStat(
            _baseDamage,
            _damagePerLevel,
            GetLevel(HelperUpgradeType.Damage));

        private void OnEnable()
        {
            if (_wallet != null)
                _wallet.MoneyChanged += OnMoneyChanged;

            if (_levelTracker != null)
                _levelTracker.Completed += OnLevelCompleted;
        }

        private void Start()
        {
            if (!IsConfigured)
            {
                Debug.LogError(
                    "HelperUpgrades: assign Wallet and Level Tracker.",
                    this);
            }

            Changed?.Invoke();
        }

        private void OnDisable()
        {
            if (_wallet != null)
                _wallet.MoneyChanged -= OnMoneyChanged;

            if (_levelTracker != null)
                _levelTracker.Completed -= OnLevelCompleted;
        }

        public void Register(Helper helper)
        {
            if (helper == null)
                return;

            _helpers.Add(helper);
            ApplyTo(helper);

            Changed?.Invoke();
        }

        public void Unregister(Helper helper)
        {
            _helpers.Remove(helper);
            Changed?.Invoke();
        }

        public int GetLevel(HelperUpgradeType type)
        {
            int index = (int)type;

            return index >= 0 && index < _levels.Length
                ? _levels[index]
                : 0;
        }

        public int GetPrice(HelperUpgradeType type)
        {
            if (!IsValidType(type) ||
                GetLevel(type) >= MaximumLevel)
            {
                return 0;
            }

            int firstPrice = type switch
            {
                HelperUpgradeType.Speed => _speedPrice,
                HelperUpgradeType.Backpack => _backpackPrice,
                HelperUpgradeType.Damage => _damagePrice,
                _ => 0
            };

            long price =
                (long)Mathf.Max(1, firstPrice) *
                (GetLevel(type) + 1L);

            return (int)Math.Min(price, int.MaxValue);
        }

        public bool CanBuy(HelperUpgradeType type)
        {
            return IsValidType(type) &&
                   IsConfigured &&
                   isActiveAndEnabled &&
                   !_isBuying &&
                   !_levelTracker.IsCompleted &&
                   HasActiveHelper() &&
                   GetLevel(type) < MaximumLevel &&
                   _wallet.CanAfford(GetPrice(type));
        }

        public bool TryBuy(HelperUpgradeType type)
        {
            if (!CanBuy(type))
                return false;

            _isBuying = true;

            try
            {
                if (!_wallet.TrySpend(GetPrice(type)))
                    return false;

                _levels[(int)type]++;

                _helpers.RemoveWhere(helper => helper == null);

                foreach (Helper helper in _helpers)
                    ApplyTo(helper);

                return true;
            }
            finally
            {
                _isBuying = false;
                Changed?.Invoke();
            }
        }

        public string GetEffectText(HelperUpgradeType type)
        {
            bool ru = YG2.lang == "ru";

            return type switch
            {
                HelperUpgradeType.Speed => ru
                    ? $"Скорость бега: {Speed:0.0}"
                    : $"Movement speed: {Speed:0.0}",

                HelperUpgradeType.Backpack => ru
                    ? $"Вместимость: {Capacity}"
                    : $"Capacity: {Capacity}",

                HelperUpgradeType.Damage => ru
                    ? $"Урон за удар: {Damage}"
                    : $"Damage per hit: {Damage}",

                _ => string.Empty
            };
        }

        private void ApplyTo(Helper helper)
        {
            helper.ApplyUpgrades(Speed, Capacity, Damage);
        }

        private bool HasActiveHelper()
        {
            foreach (Helper helper in _helpers)
            {
                if (helper != null && helper.isActiveAndEnabled)
                    return true;
            }

            return false;
        }

        private static bool IsValidType(HelperUpgradeType type)
        {
            return type >= HelperUpgradeType.Speed &&
                   type <= HelperUpgradeType.Damage;
        }

        private static int CalculateIntStat(
            int initial,
            int increase,
            int level)
        {
            long result =
                (long)Mathf.Max(1, initial) +
                (long)Mathf.Max(1, increase) * level;

            return (int)Math.Min(result, int.MaxValue);
        }

        private void OnMoneyChanged(int amount)
        {
            Changed?.Invoke();
        }

        private void OnLevelCompleted()
        {
            Changed?.Invoke();
        }
    }
}