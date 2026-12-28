using Azure.Security.KeyVault.Secrets;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace Brushka.Web.Host.IntegrationTests;

internal sealed class PanelHostFactory : WebApplicationFactory<Program>
{
    public const string PanelOrigin = "https://panel.test";
    public const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self'; img-src 'self'; "
        + "connect-src 'self'; form-action 'self' https://issuer.test; base-uri 'self'; object-src 'none'; "
        + "frame-ancestors 'none'";

    // WebApplicationFactory defaults to Development, where the host reads the developer's user secrets (ADR-0019).
    private const string EnvironmentName = "Testing";

    private static readonly Dictionary<string, string?> _defaultSettings = new()
    {
        ["Oidc:Authority"] = "https://issuer.test",
        ["Oidc:ClientId"] = "web-panel-test",
        ["Oidc:ClientSecret"] = "web-panel-secret",
        ["Oidc:AudienceScope"] = "urn:test:audience",
        ["Panel:Origin"] = PanelOrigin,
        ["Api:BaseAddress"] = "https://api.test",
        ["SessionKeys:VaultUri"] = "https://keys.test",
        ["SessionKeys:ManagedIdentityClientId"] = "00000000-0000-0000-0000-000000000001",
    };

    private readonly IEnumerable<KeyValuePair<string, string?>> _defaults;
    private readonly IReadOnlyDictionary<string, string?> _settings;
    private readonly Action<IServiceCollection>? _configureServices;
    private readonly SecretClient? _vault;

    public PanelHostFactory(
        IReadOnlyDictionary<string, string?>? settings = null,
        Action<IServiceCollection>? configureServices = null,
        string? omit = null,
        SecretClient? vault = null
    )
    {
        _defaults = _defaultSettings.Where(setting => setting.Key != omit);
        _settings = settings ?? new Dictionary<string, string?>();
        _configureServices = configureServices;
        _vault = vault;
        UseKestrel(0);
    }

    public IReadOnlyList<FakeLogRecord> Logs() => Services.GetRequiredService<FakeLogCollector>().GetSnapshot();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ConfigureEnvironment(builder);
        // Static web assets are served from the build output only in Development or a published app.
        builder.UseStaticWebAssets();
        builder.ConfigureAppConfiguration(configuration =>
            configuration.AddInMemoryCollection(_defaults).AddInMemoryCollection(_settings)
        );
        builder.ConfigureTestServices(services =>
        {
            services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddFakeLogging());
            ConfigureSessionKeys(services);
            _configureServices?.Invoke(services);
        });
    }

    private void ConfigureSessionKeys(IServiceCollection services)
    {
        if (_vault is not null)
        {
            services.AddSingleton(_vault);
            return;
        }

        var emptyStorage = Substitute.For<IXmlRepository>();
        emptyStorage.GetAllElements().Returns([]);
        services.AddSingleton(emptyStorage);
        services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
    }

    private static void ConfigureEnvironment(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);
        // Development turns these on by default; keep them outside Development so tests still catch DI mistakes.
        builder.UseDefaultServiceProvider(options =>
        {
            options.ValidateScopes = true;
            options.ValidateOnBuild = true;
        });
    }
}
