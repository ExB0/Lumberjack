using UnityEngine;
using UnloadingArea;

namespace Tutorial.Tutorial3D
{
    public class TutorialUnloadZoneBuiltCondition : ITutorialStepCondition
    {
        private readonly UnloadZone _unloadZone;

        public TutorialUnloadZoneBuiltCondition(UnloadZone unloadZone)
        {
            _unloadZone = unloadZone;
        }

        public bool IsComplete => _unloadZone != null && _unloadZone.BuiltStructure != null;

        public void Dispose()
        {
        }
    }
}
