using UI.MainMenu.Buttons;
using UnityEngine;

namespace UI.MainMenu
{
    public class MenuController : MonoBehaviour
    {
        private SmoothCanvas _canvas;
        private MenuButton[] _menuButtons;

        private void Awake()
        {
            _canvas = GetComponentInParent<SmoothCanvas>();
            _menuButtons = GetComponentsInChildren<MenuButton>();

            if (TryGetCanvas("Awake") == false)
                return;
            else
                Debug.LogWarning($"[{name}] На SmoothCanvas нет CanvasGroup!");

            SubscribeToButtons(add: true);
        }

        private void OnDestroy()
        {
            SubscribeToButtons(add: false);
        }

        public void Show() =>
           _canvas.ShowImmediate();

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