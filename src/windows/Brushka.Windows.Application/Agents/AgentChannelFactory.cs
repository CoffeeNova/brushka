using System.Diagnostics;
using System.Security.Cryptography;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Application.Time;
using Brushka.Windows.Contracts.Channel;
using Microsoft.Extensions.Logging;

namespace Brushka.Windows.Application.Agents;

internal sealed class AgentChannelFactory : IAgentChannelFactory
{
    private const string PipeNamePrefix = "Brushka.Agent.";
    private const int RandomDigits = 32;

    // There is no session in console mode.
    private const int DevelopmentSessionId = 0;

    private readonly IAgentPipes _pipes;
    private readonly IUnbiasedClock _clock;
    private readonly IPairingState _pairing;
    private readonly TimeProvider _time;
    private readonly ILogger<AgentChannel> _logger;

    public AgentChannelFactory(
        IAgentPipes pipes,
        IUnbiasedClock clock,
        IPairingState pairing,
        TimeProvider time,
        ILogger<AgentChannel> logger
    )
    {
        _pipes = pipes;
        _clock = clock;
        _pairing = pairing;
        _time = time;
        _logger = logger;
    }

    public OpenChannelResult Open(int sessionId, string userSid)
    {
        var name = PipeNamePrefix + RandomNumberGenerator.GetHexString(RandomDigits, lowercase: true);
        return Channel(_pipes.Create(name, userSid), name, sessionId);
    }

    public OpenChannelResult OpenForDevelopment()
    {
        var name = ChannelProtocol.DevelopmentPipeName;
        return Channel(_pipes.CreateForCurrentUser(name), name, DevelopmentSessionId);
    }

    private OpenChannelResult Channel(CreatePipeResult result, string name, int sessionId) =>
        result switch
        {
            AgentPipeCreated created => new AgentChannelOpened(
                new AgentChannel(created.Pipe, name, sessionId, _clock, _pairing, _time, _logger)
            ),
            PipeCreationFailedError error => error,
            null => throw new UnreachableException(),
        };
}
