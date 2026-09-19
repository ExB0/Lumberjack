using System;
using TMPro;
using UnityEngine;

namespace Player
{
    public class PlayerWallet : MonoBehaviour
    {
        [SerializeField, Min(0)]
        private int _money;
        [SerializeField]
        private TextMeshProUGUI _text;

        public event Action<int> MoneyChanged;

        public int Money => _money;
        public RectTransform RectTransform => _text != null ? _text.rectTransform : null;

        private void Awake()
        {
            _money = Mathf.Max(0, _money);
            RefreshText();
        }

        public bool CanAfford(int amount)
        {
            return amount >= 0 && _money >= amount;
        }

        public void AddMoney(int amount)
        {
            if (amount <= 0)
                return;

            _money = (int)Math.Min((long)_money + amount, int.MaxValue);
            NotifyChanged();
        }

        public bool TrySpend(int amount)
        {
            if (!CanAfford(amount))
                return false;

            if (amount == 0)
                return true;

            _money -= amount;
            NotifyChanged();
            return true;
        }

        private void NotifyChanged()
        {
            RefreshText();
            MoneyChanged?.Invoke(_money);
        }

        private void RefreshText()
        {
            if (_text != null)
                _text.text = _money.ToString();
        }
    }
}