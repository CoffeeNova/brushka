namespace Brushka.Windows.Application.Agents;

public sealed record AgentPipeCreated(IAgentPipe Pipe);

public sealed record PipeCreationFailedError(int Win32Error);

public union CreatePipeResult(AgentPipeCreated, PipeCreationFailedError);

public interface IAgentPipes
{
    CreatePipeResult Create(string name, string userSid);

    CreatePipeResult CreateForCurrentUser(string name);

    CreatePipeResult CreateForAdministrators(string name);
}
