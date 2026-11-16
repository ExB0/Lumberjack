using UI.MainMenu.Buttons;
using UnityEngine;
using GameManagers;

namespace UI.MainMenu
{
    public class MenuController : MonoBehaviour
    {
        [SerializeField] private AudioClip _buttonClick;

        private SmoothCanvas _canvas;
        private MenuButton[] _menuButtons;
        
        private void Awake()
        {
            _canvas = GetComponentInParent<SmoothCanvas>();
            _menuButtons = GetComponentsInChildren<MenuButton>();

            if (!TryGetCanvas(nameof(Awake)))
                return;

            SubscribeToButtons(add: true);
        }

        private void OnDestroy()
        {
            SubscribeToButtons(add: false);
        }

        public void Show() =>
           _canvas.ShowImmediate();

        public void Hide() =>
           _canvas.Hide();

        public void PlayButtonClick()
        {
            var soundManager = SoundManager.Instance;
            if (soundManager != null)
                soundManager.PlayUiSound(_buttonClick);
        }

        private void SubscribeToButtons(bool add)
        {
            foreach (var button in _menuButtons)
            {
                if (button == null)
                {
                    if (add)
                        Debug.LogWarning($"[{name}] В массиве _menuButtons есть null-элемент, пропускаю");
                    continue;
                }

                button.SetOwnCanvas(_canvas);
            }
        }

        private bool TryGetCanvas(string callerName)
        {
            if (_canvas == null)
            {
                Debug.LogWarning($"[{name}] {callerName} вызван, но _canvas == null");
                return false;
            }

            return true;
        }
    }
}
