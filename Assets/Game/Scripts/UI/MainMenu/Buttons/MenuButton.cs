using UnityEngine;
using UnityEngine.UI;

namespace UI.MainMenu.Buttons
{
    [RequireComponent(typeof(Button))]
    public abstract class MenuButton : MonoBehaviour
    {
        private Button _button;
        private SmoothCanvas _smoothCanvas;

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
            {
                _button.onClick.RemoveListener(OnClick);
            }
        }

        public virtual void OnClick()
        {
            _smoothCanvas.Hide();
        }

        protected void SwitchTo(SmoothCanvas target)
        {
            if (target == null)
            {
                Debug.LogError($"[{name}] SwitchTo: target == null", this);
                return;
            }

            var own = _smoothCanvas;

            if (own == null || own == target)
            {
                target.Show();
                return;
            }

            own.Hide(onComplete: () => target.Show());
        }

        public void SetOwnCanvas(SmoothCanvas smoothCanvas) => 
            _smoothCanvas = smoothCanvas;
    }
}