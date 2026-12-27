namespace Brushka.Windows.Application.Agents;

internal static class AgentLimits
{
    public static readonly TimeSpan MaximumExitTime = TimeSpan.FromSeconds(5);

    public static readonly TimeSpan HeartbeatCheckInterval = TimeSpan.FromSeconds(5);

    public static readonly TimeSpan MaximumSilence = TimeSpan.FromSeconds(30);

    // A sign-in on a slow PC is slow.
    public static readonly TimeSpan MaximumStartTime = TimeSpan.FromSeconds(60);

    public static readonly TimeSpan RefusalPause = TimeSpan.FromSeconds(1);

    public static readonly TimeSpan SessionEndPause = TimeSpan.FromSeconds(30);
}
