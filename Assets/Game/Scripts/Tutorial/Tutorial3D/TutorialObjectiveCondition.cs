using Levels;

namespace Tutorial.Tutorial3D
{
    public sealed class TutorialObjectiveCondition : ITutorialStepCondition
    {
        private readonly LevelObjectiveState _objective;

        public TutorialObjectiveCondition(LevelObjectiveState objective) => 
            _objective = objective;

        public bool IsComplete => 
            _objective.IsComplete;

        public void Dispose()
        {
        }
    }
}
