using GameResources;

namespace Tutorial.Tutorial3D
{
    public class TutorialResourceDestroyedCondition : ITutorialStepCondition
    {
        private Resource _resource;
        private bool _isComplete;

        public TutorialResourceDestroyedCondition(Resource resource)
        {
            _resource = resource;

            if (_resource == null)
            {
                _isComplete = false;
                return;
            }

            _isComplete = _resource.IsDestroyed;
            _resource.Unavailable += OnResourceUnavailable;
        }

        public bool IsComplete => 
            _isComplete;

        public void Dispose()
        {
            if (_resource != null)
            {
                _resource.Unavailable -= OnResourceUnavailable;
            }

            _resource = null;
        }

        private void OnResourceUnavailable(Resource resource)
        {
            if (resource != _resource || !resource.IsDestroyed)
            {
                return;
            }

            _isComplete = true;
        }
    }
}