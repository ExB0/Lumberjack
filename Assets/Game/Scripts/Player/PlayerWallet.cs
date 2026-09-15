using System;
using UnityEngine;

namespace Player
{
    public class PlayerWallet : MonoBehaviour
    {
        [SerializeField] private int _money;

        public int Money => _money;
        public event Action<int> OnMoneyChanged;

        public void AddMoney(int amount)
        {
            if (amount <= 0) return;
            _money += amount;
            OnMoneyChanged?.Invoke(_money);
        }

        public bool TrySpend(int amount)
        {
            if (amount <= 0 || _money < amount) return false;
            _money -= amount;
            OnMoneyChanged?.Invoke(_money);
            return true;
        }
    }
}