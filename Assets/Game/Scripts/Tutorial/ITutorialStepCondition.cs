namespace Tutorial
{
    public interface ITutorialStepCondition
    {
        bool IsComplete { get; }
        void Dispose();
    }
}
