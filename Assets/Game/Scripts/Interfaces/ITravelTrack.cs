namespace Interfaces
{
    public interface ITravelTrack
    {
        float Current { get; }

        void SetTarget(float normalizedProgress, float deltaTime);

        void SetImmediate(float normalizedProgress);
    }
}