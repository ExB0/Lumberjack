using UI;
using UnityEngine;

namespace Buildings
{
    public sealed class BuildingUpgradeBoard : MonoBehaviour
    {
        [Header("Тексты")]
        [SerializeField] private RequirementText _requirementText;
        [Header("Кнопки")]
        [SerializeField] private ButtonBuildingImprover _upgradeButton;
        [SerializeField] private BuildingIconUI _upgradeIcon;

        private UpgradableBuilding _building;
        private SmoothCanvas _smoothCanvas;

        private void OnDestroy()
        {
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

            Refresh();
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
                _upgradeButton.SetText();

                return;
            }

            int available = _building.GetAvailableAmount(stage.LootType);

            if (_requirementText != null)
            { 
                _requirementText.SetResourceAmount(stage.LootType, available, stage.Amount);
            }
        }

        public void OnUpgradeClicked()
        {
            if (_building == null)
            {
                return;
            }

            _building.TryUpgrade();

            _smoothCanvas.Hide();
        }

        public void SetUpgradableBuilding(UpgradableBuilding upgradableBuilding)
        {
            _upgradeIcon.SetUpgradableBuilding(upgradableBuilding);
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