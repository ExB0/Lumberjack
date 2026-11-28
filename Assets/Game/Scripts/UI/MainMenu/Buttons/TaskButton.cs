using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class TaskButton : CanvasMenuButton
    {
        [SerializeField] private Tasker _tasker;

        protected override Component Target => _tasker;

        public override void OnClick()
        {
            base.OnClick();
            _tasker.View.Open();
        }
    }
}