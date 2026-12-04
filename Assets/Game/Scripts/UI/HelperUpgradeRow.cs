using Helper;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YG;

namespace UI
{
    public sealed class HelperUpgradeRow : MonoBehaviour
    {
        [SerializeField] private HelperUpgrades _upgrades;
        [SerializeField] private HelperUpgradeType _type;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _levelText;
        [SerializeField] private TMP_Text _effectText;
        [SerializeField] private TMP_Text _priceText;
        [SerializeField] private Button _buyButton;
        [SerializeField] private GameObject _coinIcon;

        private static string GetLevelLabel(string language)
        {
            switch (language)
            {
                case "ru":
                    return "Уровень";

                case "tr":
                    return "Seviye";

                default:
                    return "Level";
            }
        }

        private void Awake()
        {
            if (_buyButton != null)
            {
                _buyButton.onClick.AddListener(Buy);
            }
        }

        private void OnEnable()
        {
            if (_upgrades != null)
            {
                _upgrades.Changed += Refresh;
            }

            YG2.onSwitchLang += OnLanguageChanged;
            Refresh();
        }

        private void Start()
        {
            Refresh();
        }

        private void OnDisable()
        {
            YG2.onSwitchLang -= OnLanguageChanged;

            if (_upgrades != null)
            {
                _upgrades.Changed -= Refresh;
            }
        }

        private void OnDestroy()
        {
            if (_buyButton != null)
            {
                _buyButton.onClick.RemoveListener(Buy);
            }
        }

        private void Buy()
        {
            if (_upgrades != null)
            {
                _upgrades.TryBuy(_type);
            }
        }

        private void Refresh()
        {
            bool configured = _upgrades != null && _upgrades.IsConfigured;

            int level = configured ? _upgrades.GetLevel(_type) : 0;

            bool maximum = configured && level >= _upgrades.MaximumLevel;

            if (_levelText != null)
            {
                string label = GetLevelLabel(YG2.lang);

                _levelText.text = configured ? $"{label}: {level + 1}" : "—";
            }

            if (_priceText != null)
            {
                _priceText.text = !configured ? "—" : maximum ? "MAX" : _upgrades.GetPrice(_type).ToString();
            }

            if (_coinIcon != null)
            {
                _coinIcon.SetActive(configured && !maximum);
            }

            if (_buyButton != null)
            {
                _buyButton.interactable = configured && _upgrades.CanBuy(_type);
            }
        }

        private void OnLanguageChanged(string language)
        {
            Refresh();
        }
    }
}