using UnityEngine;
using UnityEngine.UI;
using TMPro;
using YG;
using Helpers;

namespace UI
{
    public sealed class HelperUpgradeRow : MonoBehaviour
    {
        [SerializeField] private HelperUpgrades _upgrades;
        [SerializeField] private HelperUpgradeType _type;

        [Header("Texts")]
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _levelText;
        [SerializeField] private TMP_Text _effectText;
        [SerializeField] private TMP_Text _priceText;

        [Header("Purchase")]
        [SerializeField] private Button _buyButton;
        [SerializeField] private GameObject _coinIcon;

        private void Awake()
        {
            if (_buyButton != null)
                _buyButton.onClick.AddListener(Buy);
        }

        private void OnEnable()
        {
            if (_upgrades != null)
                _upgrades.Changed += Refresh;

            Refresh();
        }

        private void Start()
        {
            Refresh();
        }

        private void OnDisable()
        {
            if (_upgrades != null)
                _upgrades.Changed -= Refresh;
        }

        private void OnDestroy()
        {
            if (_buyButton != null)
                _buyButton.onClick.RemoveListener(Buy);
        }

        private void Buy()
        {
            if (_upgrades != null)
                _upgrades.TryBuy(_type);
        }

        private void Refresh()
        {
            bool configured =
                _upgrades != null && _upgrades.IsConfigured;

            int level = configured
                ? _upgrades.GetLevel(_type)
                : 0;

            bool maximum =
                configured && level >= _upgrades.MaximumLevel;
            
            if (_levelText != null)
            {
                _levelText.text = YG2.lang == "ru"
                    ? $"Уровень {level}"
                    : $"Level {level}";
            }

            if (_effectText != null)
            {
                _effectText.text = configured
                    ? _upgrades.GetEffectText(_type)
                    : string.Empty;
            }

            if (_priceText != null)
            {
                _priceText.text = !configured
                    ? "—"
                    : maximum
                        ? "MAX"
                        : _upgrades.GetPrice(_type).ToString();
            }

            if (_coinIcon != null)
                _coinIcon.SetActive(configured && !maximum);

            if (_buyButton != null)
            {
                _buyButton.interactable =
                    configured && _upgrades.CanBuy(_type);
            }
        }
    }
}