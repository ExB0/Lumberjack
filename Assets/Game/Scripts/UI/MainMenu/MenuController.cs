using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class MenuController : MonoBehaviour
    {
        private SmoothCanvas _canvas;
        private Button[] _buttons;

        public SmoothCanvas SmoothCanvas => _canvas;

        private void Awake()
        {
            _canvas = GetComponentInParent<SmoothCanvas>();
            _buttons = GetComponentsInChildren<Button>();

            if (_canvas == null)
            {
                Debug.LogWarning("в MenuController SmoothCanvas == null");
                return;
            }

            if (_buttons == null || _buttons.Length == 0)
            {
                Debug.LogWarning($"[{name}] MenuController не нашёл ни одной Button в детях");
                return;
            }

            foreach (var button in _buttons)
            {
                if (button == null)
                {
                    Debug.LogWarning($"[{name}] В массиве _buttons есть null-элемент, пропускаю");
                    continue;
                }

                button.onClick.AddListener(Hide);
            }
        }

        private void OnDestroy()
        {
            if (_buttons == null) 
                return;

            foreach (var button in _buttons)
            {
                if (button == null) 
                    continue;

                button.onClick.RemoveListener(Hide);
            }
        }

        public void Show()
        {
            if (_canvas == null)
            {
                Debug.LogWarning($"[{name}] Show вызван, но _canvas == null");
                return;
            }

            _canvas.ShowImmediate();
        }

        private void Hide()
        {
            if (_canvas == null)
            {
                Debug.LogWarning($"[{name}] Hide вызван, но _canvas == null");
                return;
            }

            _canvas.HideImmediate();
        }
    }
}