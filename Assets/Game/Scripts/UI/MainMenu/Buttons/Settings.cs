using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class Settings : MenuButton
    {
        [SerializeField] private Configurater _configurater;

        private SmoothCanvas _smoothCanvas;

        protected override void Awake()
        {
            base.Awake();

            if (_configurater == null)
            {
                Debug.LogError($"[{name}] Configurater не назначен!", this);
                return;
            }

            if (!_configurater.TryGetComponent(out _smoothCanvas))
                Debug.LogError($"[{name}] На Configurater нет SmoothCanvas!", this);
        }

        public override void OnClick()
        {
            if (_smoothCanvas == null)
            {
                Debug.LogError($"[{name}] _smoothCanvas == null", this);
                return;
            }

            _smoothCanvas.ShowImmediate();
        }
    }
}