namespace Tutorial.Tutorial3D
{
    public sealed class TutorialButtonClickCondition : ITutorialStepCondition
    {
        private readonly UnityEngine.UI.Button _button;
        public bool IsComplete { get; private set; }

        public TutorialButtonClickCondition(UnityEngine.UI.Button button)
        {
            _button = button;
            _button.onClick.AddListener(OnClicked);
        }

        private void OnClicked() => IsComplete = true;

        public void Dispose()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(OnClicked);
            }
        }
    }
}
