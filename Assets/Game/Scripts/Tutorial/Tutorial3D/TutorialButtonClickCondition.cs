namespace Tutorial.Tutorial3D
{
    public sealed class TutorialButtonClickCondition : ITutorialStepCondition
    {
        private readonly UnityEngine.UI.Button _button;

        public TutorialButtonClickCondition(UnityEngine.UI.Button button)
        {
            _button = button;
            _button.onClick.AddListener(OnClicked);
        }

        public bool IsComplete { get; private set; }

        public void Dispose()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(OnClicked);
            }
        }

        private void OnClicked() => 
            IsComplete = true;
    }
}
