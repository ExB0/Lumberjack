using TMPro;
using UnityEngine;

namespace Player
{
    public class PlayerWallet : MonoBehaviour
    {
        [SerializeField] private int _money;
        [SerializeField] private TextMeshProUGUI _text;

        public RectTransform RectTransform => _text.rectTransform;

        public void AddMoney(int amount)
        {
            if (amount <= 0) 
                return;

            _money += amount;

            _text.text = _money.ToString();
        }

        public bool TrySpend(int amount)
        {
            if (amount <= 0 || _money < amount) 
                return false;

            _money -= amount;

            return true;
        }
    }
}