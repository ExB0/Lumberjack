using Buildings;
using TMPro;
using UI;
using UI.MainMenu.Buttons;
using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class ButtonBuildingImprover : MenuButton
    {
        [SerializeField] private BuildingUpgradeBoard _buildingUpgradeBoard;
        [SerializeField] private TextMeshProUGUI _textUpgrade;
        [SerializeField] private TextMeshProUGUI _textMaximum;

        private SmoothCanvas _targetCanvas;

        protected override void Awake()
        {
            base.Awake();

            if (_buildingUpgradeBoard == null)
            {
                Debug.LogError($"[{name}] LevelSelectionController не назначен!", this);
                return;
            }

            if (!_buildingUpgradeBoard.TryGetComponent(out _targetCanvas))
                Debug.LogError($"[{name}] На LevelSelectionController нет SmoothCanvas!", this);
        }

        public override void OnClick()
        {
            SwitchTo(_targetCanvas);
            _buildingUpgradeBoard.OnUpgradeClicked();
        }

        public void SetText()
        {
            _textUpgrade.gameObject.SetActive(false);
            _textMaximum.gameObject.SetActive(true);
        }
    }
}
