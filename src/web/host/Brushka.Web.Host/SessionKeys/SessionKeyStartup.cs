namespace Brushka.Web.Host.SessionKeys;

// ASP.NET Core only logs that the keys cannot be loaded and starts anyway.
internal sealed class SessionKeyStartup : IHostedService
{
    private readonly ISessionKeyProbe _probe;

    public SessionKeyStartup(ISessionKeyProbe probe)
    {
        _probe = probe;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _probe.EncryptTestValue();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
