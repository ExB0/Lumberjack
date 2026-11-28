using UI.MainMenu.Buttons;
using UnityEngine;
using UnityEngine.UI;
using GameManagers;

namespace UI.MainMenu
{
    public class MenuController : MonoBehaviour
    {
        [SerializeField] private Button[] _clickSoundButtons = System.Array.Empty<Button>();
        [SerializeField] private AudioClip _buttonClick;

        private SmoothCanvas _canvas;
        private MenuButton[] _menuButtons;
        
        private void Awake()
        {
            foreach (Button button in _clickSoundButtons)
            {
                button.onClick.AddListener(PlayButtonClick);
            }

            _canvas = GetComponentInParent<SmoothCanvas>();
            _menuButtons = GetComponentsInChildren<MenuButton>();

            if (!TryGetCanvas(nameof(Awake)))
            {
                return;
            }

            AssignButtonCanvas();
        }

        private void OnDestroy()
        {
            foreach (Button button in _clickSoundButtons)
            {
                if (button != null)
                {
                    button.onClick.RemoveListener(PlayButtonClick);
                }
            }
        }

        public void Show() =>
           _canvas.ShowImmediate();

        public void Hide() =>
           _canvas.Hide();

        public void PlayButtonClick()
        {
            var soundManager = SoundManager.Instance;
            if (soundManager != null)
            {
                soundManager.PlayUiSound(_buttonClick);
            }
        }

        private void AssignButtonCanvas()
        {
            foreach (var button in _menuButtons)
            {
                if (button == null)
                {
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
