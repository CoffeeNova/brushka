using System.Diagnostics;
using Brushka.Windows.Application.Agents;

namespace Brushka.Windows.Service.Hosting;

// Console mode starts no agents. A developer's agent connects to this channel instead.
internal sealed class DevelopmentAgentChannel : BackgroundService
{
    private readonly IAgentChannelFactory _channels;
    private readonly ILogger<DevelopmentAgentChannel> _logger;

    public DevelopmentAgentChannel(IAgentChannelFactory channels, ILogger<DevelopmentAgentChannel> logger)
    {
        _channels = channels;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken) =>
        await (
            _channels.OpenForDevelopment() switch
            {
                AgentChannelOpened opened => Serve(opened.Channel, stoppingToken),
                PipeCreationFailedError error => Report(error),
                null => throw new UnreachableException(),
            }
        );

    private static async Task Serve(IAgentChannel channel, CancellationToken stoppingToken)
    {
        using (channel)
        {
            try
            {
                await channel.Serve(processId: null, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Nothing is lost: the service stops.
            }
        }
    }

    private Task Report(PipeCreationFailedError error)
    {
        _logger.LogWarning("Development agent pipe creation failed with error {Win32Error}.", error.Win32Error);
        return Task.CompletedTask;
    }
}
