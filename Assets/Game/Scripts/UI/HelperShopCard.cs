using UnityEngine;
using UnityEngine.UI;

using TMPro;

using Helpers;
using Loot;

namespace UI
{
    public sealed class HelperShopCard : MonoBehaviour
    {
        [SerializeField] private HelperShop _shop;
        [SerializeField] private LootType _type;
        [SerializeField] private Button _buyButton;
        [SerializeField] private TMP_Text _priceText;
        [SerializeField] private GameObject _lockedIcon;
        [SerializeField] private GameObject _purchasedLabel;

        private void Awake()
        {
            if (_buyButton != null)
            {
                _buyButton.onClick.AddListener(
                    OnBuyButtonClicked);
            }
        }

        private void OnEnable()
        {
            if (_shop != null)
            {
                _shop.Changed += OnShopChanged;
            }

            Refresh();
        }

        private void OnDisable()
        {
            if (_shop != null)
            {
                _shop.Changed -= OnShopChanged;
            }
        }

        private void OnDestroy()
        {
            if (_buyButton != null)
            {
                _buyButton.onClick.RemoveListener(
                    OnBuyButtonClicked);
            }
        }

        public void Refresh()
        {
            HelperPurchaseState state =
                _shop != null
                    ? _shop.GetState(_type)
                    : HelperPurchaseState.Locked;

            if (_lockedIcon != null)
            {
                _lockedIcon.SetActive(
                    state == HelperPurchaseState.Locked);
            }

            if (_purchasedLabel != null)
            {
                _purchasedLabel.SetActive(
                    state == HelperPurchaseState.Purchased);
            }

            if (_priceText != null)
            {
                _priceText.text =
                    _shop != null
                        ? _shop.GetPrice(_type).ToString()
                        : string.Empty;

                _priceText.gameObject.SetActive(
                    state == HelperPurchaseState.Available);
            }

            if (_buyButton != null)
            {
                _buyButton.interactable =
                    _shop != null &&
                    _shop.CanPurchase(_type);
            }
        }

        private void OnBuyButtonClicked()
        {
            if (_shop == null)
            {
                return;
            }

            _shop.TryPurchase(_type);

            Refresh();
        }

        private void OnShopChanged()
        {
            Refresh();
        }
    }
}