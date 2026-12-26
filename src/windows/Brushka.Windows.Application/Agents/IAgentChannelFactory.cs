namespace Brushka.Windows.Application.Agents;

public sealed record AgentChannelOpened(IAgentChannel Channel);

public union OpenChannelResult(AgentChannelOpened, PipeCreationFailedError);

public interface IAgentChannelFactory
{
    OpenChannelResult Open(int sessionId, string userSid);

    OpenChannelResult OpenForDevelopment();
}
