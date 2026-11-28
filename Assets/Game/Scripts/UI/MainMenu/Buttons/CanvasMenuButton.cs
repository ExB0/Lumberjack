using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public abstract class CanvasMenuButton : MenuButton
    {
        private SmoothCanvas _targetCanvas;

        protected abstract Component Target { get; }

        protected virtual bool HideWithoutTarget => true;

        protected override void Awake()
        {
            base.Awake();

            Component target = Target;
            if (target == null)
            {
                if (HideWithoutTarget)
                {
                    gameObject.SetActive(false);
                }
                else
                {
                    Debug.LogError($"[{name}] Не назначена целевая панель.", this);
                }

                return;
            }

            if (!target.TryGetComponent(out _targetCanvas))
            {
                Debug.LogError($"[{name}] На {target.name} нет SmoothCanvas.", this);
            }
        }

        public override void OnClick()
        {
            SwitchTo(_targetCanvas);
        }
    }
}
