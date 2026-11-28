using UI;
using UI.MainMenu.Buttons;
using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class Upgrader : MenuButton
    {
        [SerializeField] private ShopUpgrader _shopUpgrader;

        private SmoothCanvas _targetCanvas;

        protected override void Awake()
        {
            base.Awake();

            if (_shopUpgrader == null)
            {
                //Debug.LogError($"[{name}] LevelSelectionController не назначен!", this);
                gameObject.SetActive(false);
                return;
            }

            if (!_shopUpgrader.TryGetComponent(out _targetCanvas))
                Debug.LogError($"[{name}] На LevelSelectionController нет SmoothCanvas!", this);
        }

        public override void OnClick()
        {
            SwitchTo(_targetCanvas);
        }
    }
}
