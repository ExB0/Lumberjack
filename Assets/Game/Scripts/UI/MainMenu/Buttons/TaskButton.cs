using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class TaskButton : MenuButton
    {
        [SerializeField] private Tasker _tasker;

        private SmoothCanvas _targetCanvas;

        protected override void Awake()
        {
            base.Awake();

            if (_tasker == null)
            {
                //Debug.LogError($"[{name}] LevelSelectionController не назначен!", this);
                gameObject.SetActive(false);
                return;
            }

            if (!_tasker.TryGetComponent(out _targetCanvas))
            {
                Debug.LogError($"[{name}] На LevelSelectionController нет SmoothCanvas!", this);
            }
        }

        public override void OnClick()
        {
            SwitchTo(_targetCanvas);
            _tasker.View.Open();
        }
    }
}