using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Agent.Connection;

internal sealed record AgentArguments(string PipeName)
{
    public static ParseArgumentsResult Parse(string[] args) =>
        args switch
        {
            [ChannelProtocol.PipeArgument, { Length: > 0 } pipeName] => new AgentArguments(pipeName),
            [ResetProtocol.ResetArgument] => new ResetArguments(),
            _ => new InvalidArgumentsError(),
        };
}

internal sealed record ResetArguments;

internal sealed record InvalidArgumentsError;

internal union ParseArgumentsResult(AgentArguments, ResetArguments, InvalidArgumentsError);
