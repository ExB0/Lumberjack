using UnityEngine;
using UnityEngine.UI;

namespace UI.MainMenu.Buttons
{
    public abstract class MenuButton : MonoBehaviour
    {
        private Button _button;

        public Button Button => _button;

        protected virtual void Awake()
        {
            _button = GetComponent<Button>();

            if (_button == null)
            {
                Debug.LogError($"[{name}] Нет компонента UI.Button!", this);
                enabled = false;
                return;
            }

            _button.onClick.AddListener(OnClick);
        }

        protected virtual void OnDestroy()
        {
            if (_button != null)
                _button.onClick.RemoveListener(OnClick);
        }

        public virtual void OnClick() { }
    }
}