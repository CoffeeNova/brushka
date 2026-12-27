using Brushka.Windows.Application.Sessions;
using Microsoft.Extensions.Logging;

namespace Brushka.Windows.Application.Agents;

internal sealed class SessionAgentFactory : ISessionAgentFactory
{
    private readonly IAgentChannelFactory _channels;
    private readonly IAgentProcesses _processes;
    private readonly AgentExecutable _executable;
    private readonly IRestartBackoff _backoff;
    private readonly TimeProvider _time;
    private readonly ILogger<SessionAgent> _logger;

    public SessionAgentFactory(
        IAgentChannelFactory channels,
        IAgentProcesses processes,
        AgentExecutable executable,
        IRestartBackoff backoff,
        TimeProvider time,
        ILogger<SessionAgent> logger
    )
    {
        _channels = channels;
        _processes = processes;
        _executable = executable;
        _backoff = backoff;
        _time = time;
        _logger = logger;
    }

    public ISessionAgent Create(SignIn signIn) =>
        new SessionAgent(signIn, _channels, _processes, _executable, _backoff, _time, _logger);
}
