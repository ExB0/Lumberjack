using UI.MainMenu.Buttons;
using UnityEngine;
using UnityEngine.UI;

namespace UI.MainMenu
{
    public class MenuController : MonoBehaviour
    {
        [SerializeField] private Image _gameName;

        private SmoothCanvas _canvas;
        private CanvasGroup _canvasGroup;
        private MenuButton[] _menuButtons;

        private void Awake()
        {
            _canvas = GetComponentInParent<SmoothCanvas>();
            _menuButtons = GetComponentsInChildren<MenuButton>();

            if (TryGetCanvas("Awake") == false)
                return;

            if (_canvas.TryGetComponent(out CanvasGroup canvasGroup))
                _canvasGroup = canvasGroup;
            else
                Debug.LogWarning($"[{name}] На SmoothCanvas нет CanvasGroup!");

            SubscribeToButtons(add: true);
        }

        private void OnDestroy()
        {
            SubscribeToButtons(add: false);
        }

        private void Update() =>
            SyncGameNameAlpha();

        public void Show() =>
           _canvas.ShowImmediate();

        private void SyncGameNameAlpha()
        {
            if (_gameName == null || _canvasGroup == null)
                return;

            var alpha = _canvasGroup.alpha;
            var color = _gameName.color;

            if (Mathf.Approximately(color.a, alpha) == false)
            {
                color.a = alpha;
                _gameName.color = color;
            }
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