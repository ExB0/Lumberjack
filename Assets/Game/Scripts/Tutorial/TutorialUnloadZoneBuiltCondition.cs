using UnloadingArea;

namespace Tutorial
{
    public class TutorialUnloadZoneBuiltCondition : ITutorialStepCondition
    {
        private readonly UnloadZone _unloadZone;

        public TutorialUnloadZoneBuiltCondition(UnloadZone unloadZone)
        {
            _unloadZone = unloadZone;
        }

        public bool IsComplete => _unloadZone != null && _unloadZone.BuiltTrader != null;

        public void Dispose()
        {
        }
    }
}
