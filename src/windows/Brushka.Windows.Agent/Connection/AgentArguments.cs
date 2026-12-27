using Brushka.Windows.Contracts.Channel;

namespace Brushka.Windows.Agent.Connection;

internal sealed record AgentArguments(string PipeName)
{
    public static ParseArgumentsResult Parse(string[] args)
    {
        if (args is [ChannelProtocol.PipeArgument, { Length: > 0 } pipeName])
            return new AgentArguments(pipeName);

        return new InvalidArgumentsError();
    }
}

internal sealed record InvalidArgumentsError;

internal union ParseArgumentsResult(AgentArguments, InvalidArgumentsError);
