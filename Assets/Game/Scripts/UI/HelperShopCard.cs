using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Helper;
using Loot;

namespace UI
{
    public sealed class HelperShopCard : MonoBehaviour
    {
        [SerializeField] private HelperShop _shop;
        [SerializeField] private LootType _type;

        [Header("Information frame")]
        [SerializeField] private Button _buyButton;
        [SerializeField] private TMP_Text _priceText;
        [SerializeField] private GameObject _priceGroup;
        [SerializeField] private TMP_Text _lockedMessage;

        [Header("Card")]
        [SerializeField] private GameObject _lockedIcon;
        [SerializeField] private GameObject _purchasedLabel;

        private void Awake()
        {
            if (_buyButton != null)
            {
                _buyButton.onClick.AddListener(OnBuyButtonClicked);
            }
        }

        private void OnEnable()
        {
            if (_shop != null)
            {
                _shop.Changed += Refresh;
            }

            Refresh();
        }

        private void Start()
        {
            Refresh();
        }

        private void OnDisable()
        {
            if (_shop != null)
            {
                _shop.Changed -= Refresh;
            }
        }

        private void OnDestroy()
        {
            if (_buyButton != null)
            {
                _buyButton.onClick.RemoveListener(OnBuyButtonClicked);
            }
        }

        public void Refresh()
        {
            HelperPurchaseState state = _shop != null
                ? _shop.GetState(_type)
                : HelperPurchaseState.Locked;

            bool locked = state == HelperPurchaseState.Locked;
            bool available = state == HelperPurchaseState.Available;
            bool purchased = state == HelperPurchaseState.Purchased;

            if (_lockedIcon != null)
            {
                _lockedIcon.SetActive(locked);
            }

            if (_lockedMessage != null)
            {
                _lockedMessage.gameObject.SetActive(locked);
            }

            if (_priceGroup != null)
            {
                _priceGroup.SetActive(available);
            }

            if (_priceText != null)
            {
                _priceText.text = _shop != null
                    ? _shop.GetPrice(_type).ToString()
                    : string.Empty;
            }

            if (_purchasedLabel != null)
            {
                _purchasedLabel.SetActive(purchased);
            }

            if (_buyButton != null)
            {
                _buyButton.interactable =
                    available &&
                    _shop != null &&
                    _shop.CanPurchase(_type);
            }
        }

        private void OnBuyButtonClicked()
        {
            if (_shop != null)
            {
                _shop.TryPurchase(_type);
            }

            Refresh();
        }
    }
}
