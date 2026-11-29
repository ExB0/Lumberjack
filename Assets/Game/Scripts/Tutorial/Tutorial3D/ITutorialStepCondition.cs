namespace Tutorial.Tutorial3D
{
    public interface ITutorialStepCondition
    {
        bool IsComplete { get; }

        void Dispose();
    }
}