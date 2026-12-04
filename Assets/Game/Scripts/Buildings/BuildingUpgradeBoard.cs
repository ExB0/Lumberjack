using System.Collections.Generic;
using UI;
using UI.MainMenu.Buttons;
using UnityEngine;
using UnloadingArea;

namespace Buildings
{
    public sealed class BuildingUpgradeBoard : MonoBehaviour
    {
        [SerializeField] private RequirementText _requirementText;
        [SerializeField] private ButtonBuildingImprover _upgradeButton;
        [SerializeField] private BuildingIconUI _upgradeIcon;

        private UpgradableBuilding _building;
        private SmoothCanvas _smoothCanvas;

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
                Debug.LogError("[UpgradeBoard] Building is NULL");
                return;
            }

            BuildingUpgradeStage stage = _building.NextStage;

            if (stage == null)
            {
                _upgradeButton.SetText();
                if (_requirementText != null)
                {
                    _requirementText.SetText(string.Empty);
                }

                return;
            }

            List<UnloadRequirement> displayReqs = new List<UnloadRequirement>();

            foreach (var cost in stage.Costs)
            {
                if (cost == null)
                {
                    continue;
                }

                var req = new UnloadRequirement(cost.LootType, cost.RequiredAmount);

                int paid = cost.RequiredAmount - cost.Remaining;

                int availableInBackpack = _building.GetAvailableAmount(cost.LootType);

                req.AddUnloaded(paid + availableInBackpack);

                displayReqs.Add(req);
            }

            if (_requirementText != null)
            {
                _requirementText.SetWhatNeed(displayReqs);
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
            if (_upgradeIcon != null)
            {
                _upgradeIcon.SetUpgradableBuilding(upgradableBuilding);
            }
        }

        private void OnDestroy() => ReleaseBuilding();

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