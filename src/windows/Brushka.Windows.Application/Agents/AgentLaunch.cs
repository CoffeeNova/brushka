using Brushka.Windows.Contracts.Channel;

namespace Brushka.Windows.Application.Agents;

public sealed record AgentLaunch(string Executable, string CommandLine, int SessionId)
{
    // The quotes keep a path with spaces one argument. The executable is also passed on its own, so it is never
    // parsed from this line.
    public static AgentLaunch Create(string executable, string pipeName, int sessionId) =>
        new(executable, $"\"{executable}\" {ChannelProtocol.PipeArgument} {pipeName}", sessionId);
}
