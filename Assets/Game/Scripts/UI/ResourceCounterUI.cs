using TMPro;
using Loot;
using UnityEngine;
using Player;

namespace UI
{
    public class ResourceCounterUI : MonoBehaviour
    {
        [Header("Resource")]
        [SerializeField] private LootType _lootType;
        [SerializeField] private BackpackStacks _backpack;

        private TMP_Text _amountText;

        private void Awake()
        {
            _amountText = GetComponentInChildren<TMP_Text>();

            if (_amountText == null)
            {
                Debug.LogError("TMP_Text not found.");
                return;
            }

            if (_backpack == null)
            {
                Debug.LogError("BackpackStacks not found.");
                return;
            }
        }

        private void OnEnable()
        {
            if (_backpack == null)
                return;

            _backpack.ResourceChanged += OnResourceChanged;

            UpdateAmount(_backpack.GetAmount(_lootType));
        }

        private void OnDisable()
        {
            if (_backpack == null)
                return;

            _backpack.ResourceChanged -= OnResourceChanged;
        }

        private void OnResourceChanged(LootType lootType,int amount)
        {
            if (lootType != _lootType)
                return;

            UpdateAmount(amount);
        }

        private void UpdateAmount(int amount)
        {
            if (_amountText == null)
                return;

            _amountText.text = amount.ToString();
        }
    }
}