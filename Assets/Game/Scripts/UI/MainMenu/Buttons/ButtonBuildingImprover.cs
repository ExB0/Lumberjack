using Buildings;
using UI;
using UI.MainMenu.Buttons;
using UnityEngine;

public class ButtonBuildingImprover : MenuButton
{
    [SerializeField] private BuildingUpgradeBoard _buildingUpgradeBoard;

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
    }
}
