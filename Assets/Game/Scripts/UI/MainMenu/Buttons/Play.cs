using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class Play : MenuButton
    {
        [SerializeField] private LevelSelectionController _levelSelectionController;

        private SmoothCanvas _targetCanvas;

        protected override void Awake()
        {
            base.Awake();

            if (_levelSelectionController == null)
            {
                Debug.LogError($"[{name}] LevelSelectionController не назначен!", this);
                return;
            }

            if (!_levelSelectionController.TryGetComponent(out _targetCanvas))
            {
                Debug.LogError($"[{name}] На LevelSelectionController нет SmoothCanvas!", this);
            }
        }

        public override void OnClick()
        {
            SwitchTo(_targetCanvas);
        }
    }
}