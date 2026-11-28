using Buildings;
using TMPro;
using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class ButtonBuildingImprover : CanvasMenuButton
    {
        [SerializeField] private BuildingUpgradeBoard _buildingUpgradeBoard;

        [SerializeField] private TextMeshProUGUI _textUpgrade;

        [SerializeField] private TextMeshProUGUI _textMaximum;

        protected override Component Target => _buildingUpgradeBoard;
        protected override bool HideWithoutTarget => false;

        public void SetText()
        {
            _textUpgrade.gameObject.SetActive(false);
            _textMaximum.gameObject.SetActive(true);
        }

        public override void OnClick()
        {
            base.OnClick();
            _buildingUpgradeBoard.OnUpgradeClicked();
        }
    }
}
