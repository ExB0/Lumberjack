namespace Interfaces
{
    public interface ITravelTrack
    {
        void SetTarget(float normalizedProgress, float deltaTime);

        void SetImmediate(float normalizedProgress);

        float Current { get; }
    }
}