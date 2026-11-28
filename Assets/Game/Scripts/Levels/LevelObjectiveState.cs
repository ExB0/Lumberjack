namespace Levels
{
    public sealed class LevelObjectiveState
    {
        public LevelObjectiveState(LevelObjectiveDefinition definition)
        {
            Definition = definition;
        }

        public LevelObjectiveDefinition Definition { get; }
        public int CurrentAmount { get; private set; }
        public int RequiredAmount => Definition.RequiredAmount;
        public bool IsComplete => CurrentAmount >= RequiredAmount;

        public float Progress => RequiredAmount > 0
            ? (float)CurrentAmount / RequiredAmount
            : 0f;

        public bool AddProgress(int amount)
        {
            if (IsComplete || amount <= 0)
            {
                return false;
            }

            CurrentAmount = (int)System.Math.Min(
                (long)RequiredAmount,
                (long)CurrentAmount + amount);

            return true;
        }

        public bool Complete()
        {
            if (IsComplete)
            {
                return false;
            }

            CurrentAmount = RequiredAmount;
            return true;
        }
    }
}
