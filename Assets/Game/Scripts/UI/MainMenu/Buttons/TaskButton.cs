using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class TaskButton : MenuButton
    {
        [SerializeField] private LevelObjectivesView _objectivesView;

        private SmoothCanvas _targetCanvas;

        protected override void Awake()
        {
            base.Awake();

            if (_objectivesView == null)
            {
                Debug.LogError($"[{name}] LevelSelectionController не назначен!", this);
                return;
            }

            if (!_objectivesView.TryGetComponent(out _targetCanvas))
                Debug.LogError($"[{name}] На LevelSelectionController нет SmoothCanvas!", this);
        }

        public override void OnClick()
        {
            SwitchTo(_targetCanvas);
            _objectivesView.Open();
        }
    }
}