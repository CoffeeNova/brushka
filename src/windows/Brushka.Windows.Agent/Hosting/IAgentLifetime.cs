namespace Brushka.Windows.Agent.Hosting;

internal interface IAgentLifetime
{
    int ExitCode { get; }

    void SessionEnding();

    Task Run(string pipeName);
}
