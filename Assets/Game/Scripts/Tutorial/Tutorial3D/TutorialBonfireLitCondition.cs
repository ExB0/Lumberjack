using Interactables;

namespace Tutorial.Tutorial3D
{
    public sealed class TutorialBonfireLitCondition : ITutorialStepCondition
    {
        private readonly CampfireResourceTaker _campfire;

        private bool _isComplete;

        public TutorialBonfireLitCondition(CampfireResourceTaker campfire)
        {
            _campfire = campfire;

            if (_campfire != null && _campfire.IsLit)
            {
                _isComplete = true;
                return;
            }

            _campfire.Fired += OnBonfireLit;
        }

        public bool IsComplete => 
            _isComplete;

        public void Dispose()
        {
            _campfire.Fired -= OnBonfireLit;
        }

        private void OnBonfireLit(CampfireResourceTaker campfire)
        {
            if (campfire == _campfire)
            {
                _isComplete = true;
            }
        }
    }
}