using Buildings;

namespace Tutorial.Tutorial3D
{
    public class TutorialBuildingImproved : ITutorialStepCondition
    {
        private readonly UpgradableBuilding _building;

        private bool _isComplete;

        public TutorialBuildingImproved(UpgradableBuilding building)
        {
            _building = building;

            if (_building != null)
            {
                _building.Upgraded += OnBuildingUpgraded;
            }
        }

        public bool IsComplete => 
            _isComplete;

        public void Dispose()
        {
            if (_building != null)
            {
                _building.Upgraded -= OnBuildingUpgraded;
            }
        }

        private void OnBuildingUpgraded()
        {
            _isComplete = true;
        }
    }
}
