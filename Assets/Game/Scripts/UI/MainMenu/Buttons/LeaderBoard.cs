using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class LeaderBoard : MenuButton
    {
        [SerializeField] private SmoothCanvas _targetCanvas;

        public override void OnClick() => SwitchTo(_targetCanvas);
    }
}
