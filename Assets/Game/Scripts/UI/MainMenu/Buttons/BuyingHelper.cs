using UI;
using UI.MainMenu.Buttons;
using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class BuyingHelper : MenuButton
    {
        [SerializeField] private ShopHelper _shopHelper;

        private SmoothCanvas _targetCanvas;

        protected override void Awake()
        {
            base.Awake();

            if (_shopHelper == null)
            {
                //Debug.LogError($"[{name}] LevelSelectionController не назначен!", this);
                gameObject.SetActive(false);
                return;
            }

            if (!_shopHelper.TryGetComponent(out _targetCanvas))
                Debug.LogError($"[{name}] На LevelSelectionController нет SmoothCanvas!", this);
        }

        public override void OnClick()
        {
            SwitchTo(_targetCanvas);
        }
    }
}
