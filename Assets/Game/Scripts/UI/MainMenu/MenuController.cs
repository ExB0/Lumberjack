using UnityEngine;
using UnityEngine.UI;

namespace UI.MainMenu
{
    public class MenuController : MonoBehaviour
    {
        [SerializeField] private Image _gameName;

        private SmoothCanvas _canvas;
        private Button[] _buttons;

        private void Awake()
        {
            _canvas = GetComponentInParent<SmoothCanvas>();
            _buttons = GetComponentsInChildren<Button>();

            if (TryGetCanvas("Awake") == false)
                return;

            if (_buttons == null || _buttons.Length == 0)
            {
                Debug.LogWarning($"[{name}] MenuController не нашёл ни одной Button в детях");
                return;
            }

            SubscribeToButtons(add: true);
        }

        private void OnDestroy()
        {
            SubscribeToButtons(add: false);
        }

        public void Show() =>
            SetVisibility(show: true, callerName: nameof(Show));

        private void Hide() =>
            SetVisibility(show: false, callerName: nameof(Hide));

        private void SetVisibility(bool show, string callerName)
        {
            if (TryGetCanvas(callerName) == false)
                return;

            if (show)
            {
                _gameName.gameObject.SetActive(true);
                _canvas.ShowImmediate();
            }
            else
            {
                _gameName.gameObject.SetActive(false);
                _canvas.HideImmediate();
            }
        }

        private void SubscribeToButtons(bool add)
        {
            if (_buttons == null)
                return;

            foreach (var button in _buttons)
            {
                if (button == null)
                {
                    if (add)
                        Debug.LogWarning($"[{name}] В массиве _buttons есть null-элемент, пропускаю");
                    continue;
                }

                if (add)
                    button.onClick.AddListener(Hide);
                else
                    button.onClick.RemoveListener(Hide);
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