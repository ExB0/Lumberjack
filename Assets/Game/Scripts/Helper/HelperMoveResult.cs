namespace Helpers
{
    public enum HelperMoveResult
    {
        Arrived,
        TargetUnavailable,
        PathUnavailable,
        AgentUnavailable,
        Stuck,
        TimedOut,
        Interrupted,
        Busy
    }
}
