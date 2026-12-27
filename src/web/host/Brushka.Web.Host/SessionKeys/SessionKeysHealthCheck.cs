using System.Security.Cryptography;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Brushka.Web.Host.SessionKeys;

internal sealed class SessionKeysHealthCheck : IHealthCheck
{
    private readonly ISessionKeyProbe _probe;

    public SessionKeysHealthCheck(ISessionKeyProbe probe)
    {
        _probe = probe;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    ) => Task.FromResult(Check());

    private HealthCheckResult Check()
    {
        try
        {
            _probe.EncryptTestValue();
            return HealthCheckResult.Healthy();
        }
        catch (CryptographicException exception)
        {
            return HealthCheckResult.Unhealthy("The session keys are not usable.", exception);
        }
    }
}
