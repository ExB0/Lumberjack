using System;

using UnityEngine;

using TMPro;

namespace Player
{
    public class PlayerWallet : MonoBehaviour
    {
        private const int MinimumMoney = 0;

        [SerializeField, Min(MinimumMoney)] private int _money;
        [SerializeField] private TextMeshProUGUI _moneyText;

        public event Action<int> MoneyChanged;

        public int Money => _money;

        public RectTransform RectTransform =>
            _moneyText != null
                ? _moneyText.rectTransform
                : null;

        private void Awake()
        {
            _money = Mathf.Max(
                MinimumMoney,
                _money);

            RefreshMoneyText();
        }

        public bool CanAfford(int amount)
        {
            return amount >= MinimumMoney &&
                   _money >= amount;
        }

        public void AddMoney(int amount)
        {
            if (amount <= MinimumMoney)
            {
                return;
            }

            long newAmount =
                (long)_money + amount;

            _money = (int)Math.Min(
                newAmount,
                int.MaxValue);

            NotifyMoneyChanged();
        }

        public bool TrySpend(int amount)
        {
            if (!CanAfford(amount))
            {
                return false;
            }

            if (amount == MinimumMoney)
            {
                return true;
            }

            _money -= amount;

            NotifyMoneyChanged();

            return true;
        }

        private void NotifyMoneyChanged()
        {
            RefreshMoneyText();

            MoneyChanged?.Invoke(_money);
        }

        private void RefreshMoneyText()
        {
            if (_moneyText == null)
            {
                return;
            }

            _moneyText.text =
                _money.ToString();
        }
    }
}