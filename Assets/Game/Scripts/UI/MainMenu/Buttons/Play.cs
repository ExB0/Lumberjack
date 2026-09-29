using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class Play : MenuButton
    {
        [SerializeField] private LevelSelectionController _levelSelectionController;

        private SmoothCanvas _smoothCanvas;

        protected override void Awake()
        {
            base.Awake();

            if (_levelSelectionController == null)
            {
                Debug.LogError($"[{name}] LevelSelectionController не назначен!", this);
                return;
            }

            if (!_levelSelectionController.TryGetComponent(out _smoothCanvas))
                Debug.LogError($"[{name}] Ќа LevelSelectionController нет SmoothCanvas!", this);
        }

        public override void OnClick()
        {
            if (_smoothCanvas == null)
            {
                Debug.LogError($"[{name}] _smoothCanvas == null, показывать нечего", this);
                return;
            }

            _smoothCanvas.ShowImmediate();
        }
    }
}