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

            _campfire.Fired += HandleBonfireLit;
        }

        public bool IsComplete => _isComplete;

        private void HandleBonfireLit(CampfireResourceTaker campfire)
        {
            if (campfire == _campfire)
            {
                _isComplete = true;
            }
        }

        public void Dispose()
        {
            _campfire.Fired -= HandleBonfireLit;
        }
    }
}