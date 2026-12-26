namespace Brushka.Windows.Agent.Hosting;

internal interface IAgentLifetime
{
    int ExitCode { get; }

    void SessionEnding();

    // Keeps the connection to the service, and ends the application when there is no channel.
    Task Run(string pipeName);
}
