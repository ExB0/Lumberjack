using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class Play : CanvasMenuButton
    {
        [SerializeField] private LevelSelectionController _levelSelectionController;

        protected override Component Target => _levelSelectionController;

        protected override bool HideWithoutTarget => false;
    }
}