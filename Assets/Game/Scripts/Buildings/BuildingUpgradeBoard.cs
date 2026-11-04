using TMPro;
using UI;
using UnityEngine;
using UnityEngine.UI;

namespace Buildings
{
    public sealed class BuildingUpgradeBoard : MonoBehaviour
    {
        [Header("Тексты")]
        [SerializeField] private TMP_Text _costText;
        [SerializeField] private TMP_Text _upgradeLabel;

        [Header("Кнопки")]
        [SerializeField] private Button _upgradeButton;

        [Header("Тексты")]
        [SerializeField] private string _levelFormat = "Уровень: {0} / {1}";
        [SerializeField] private string _costFormat = "{0}: {1} / {2}";
        [SerializeField] private string _maxLevelText = "Максимальный уровень";
        [SerializeField] private string _upgradeButtonText = "Улучшить";
        [SerializeField] private string _maxLevelButtonText = "Максимум";

        private UpgradableBuilding _building;
        private SmoothCanvas _smoothCanvas;

        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            if (_upgradeButton != null)
            {
                _upgradeButton.onClick.AddListener(OnUpgradeClicked);
            }
        }

        private void OnDestroy()
        {
            if (_upgradeButton != null)
            {
                _upgradeButton.onClick.RemoveListener(OnUpgradeClicked);
            }

            ReleaseBuilding();
        }

        public void Show(UpgradableBuilding building)
        {
            if (building == null)
            {
                return;
            }

            if (_building != building)
            {
                ReleaseBuilding();

                _building = building;
                _building.Changed += Refresh;
            }

            if (_smoothCanvas == null)
            {
                _smoothCanvas = GetComponent<SmoothCanvas>();
            }

            _smoothCanvas.Show();
            //gameObject.SetActive(true);

            Refresh();
        }

        public void Hide()
        {
            //gameObject.SetActive(false);
            _smoothCanvas.Hide();
            ReleaseBuilding();
        }

        public void Refresh()
        {
            if (_building == null)
            {
                return;
            }

            BuildingUpgradeStage stage = _building.NextStage;

            if (stage == null)
            {
                if (_costText != null)
                {
                    _costText.text = _maxLevelText;
                }

                if (_upgradeLabel != null)
                {
                    _upgradeLabel.text = _maxLevelButtonText;
                }

                if (_upgradeButton != null)
                {
                    _upgradeButton.interactable = false;
                }

                return;
            }

            int available = _building.GetAvailableAmount(stage.LootType);

            if (_costText != null)
            {
                _costText.text = string.Format(
                    _costFormat,
                    LootNames.Get(stage.LootType),
                    available,
                    stage.Amount);
            }

            if (_upgradeLabel != null)
            {
                _upgradeLabel.text = _upgradeButtonText;
            }

            if (_upgradeButton != null)
            {
                _upgradeButton.interactable = _building.CanUpgrade;
            }
        }

        private void OnUpgradeClicked()
        {
            if (_building == null)
            {
                return;
            }

            _building.TryUpgrade();

            //Refresh();
            _smoothCanvas.Hide();
            //gameObject.SetActive(false);
        }

        private void ReleaseBuilding()
        {
            if (_building != null)
            {
                _building.Changed -= Refresh;
            }

            _building = null;
        }
    }
}
