using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class Settings : MenuButton
    {
        [SerializeField] private Configurater _configurater;

        private SmoothCanvas _targetCanvas;

        protected override void Awake()
        {
            base.Awake();

            if (_configurater == null)
            {
                //Debug.LogError($"[{name}] Configurater не назначен!", this);
                gameObject.SetActive(false);
                return;
            }

            if (!_configurater.TryGetComponent(out _targetCanvas))
            {
                Debug.LogError($"[{name}] На Configurater нет SmoothCanvas!", this);
            }
        }

        public override void OnClick()
        {
            SwitchTo(_targetCanvas);
        }
    }
}