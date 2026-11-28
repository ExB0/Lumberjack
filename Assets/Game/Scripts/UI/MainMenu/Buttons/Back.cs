using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class Back : MenuButton
    {
        [SerializeField] private MenuController _menuController;

        private SmoothCanvas _ownCanvas;

        protected override void Awake()
        {
            base.Awake();

            _ownCanvas = GetComponentInParent<SmoothCanvas>();

            if (_menuController == null)
            {
                Debug.LogError($"[{name}] MenuController не назначен в инспекторе!", this);
            }

            if (_ownCanvas == null)
            {
                Debug.LogError($"[{name}] SmoothCanvas не найден в родителях!", this);
            }
        }

        public override void OnClick()
        {
            if (_menuController == null || _ownCanvas == null)
            {
                Debug.LogError($"[{name}] Невозможно выполнить OnClick — не хватает ссылок!", this);
                return;
            }

            _ownCanvas.Hide(onComplete: () => _menuController.Show());
        }
    }
}