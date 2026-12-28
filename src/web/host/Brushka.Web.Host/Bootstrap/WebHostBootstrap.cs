using Brushka.Shared.Contracts.Panel;
using Brushka.Web.Host.Configuration;
using Brushka.Web.Host.Csrf;
using Brushka.Web.Host.ErrorHandling;
using Brushka.Web.Host.Forwarding;
using Brushka.Web.Host.PanelFiles;
using Brushka.Web.Host.SessionKeys;
using Brushka.Web.Host.SignIn;
using Microsoft.Extensions.Options;
using Yarp.ReverseProxy.Forwarder;

namespace Brushka.Web.Host.Bootstrap;

internal static class WebHostBootstrap
{
    private const string ReadyTag = "ready";

    private static readonly Dictionary<string, LogLevel> _categoryLimits = new()
    {
        // These log request addresses with their query strings, which can carry authorization codes.
        ["Microsoft.AspNetCore.Hosting.Diagnostics"] = LogLevel.Warning,
        ["Yarp.ReverseProxy.Forwarder.HttpForwarder"] = LogLevel.Warning,

        // It logs the addresses of parents.
        ["Microsoft.AspNetCore.HttpOverrides.ForwardedHeadersMiddleware"] = LogLevel.Warning,

        // On Debug it writes a stored key that it cannot read into the log, with its secret value.
        ["Microsoft.AspNetCore.DataProtection.KeyManagement.XmlKeyManager"] = LogLevel.Information,

        // Its error records can hold tokens and account data. SignInEvents logs every failure without them.
        ["Microsoft.AspNetCore.Authentication.OpenIdConnect.OpenIdConnectHandler"] = LogLevel.None,
    };

    extension(WebApplicationBuilder builder)
    {
        // User secrets are added first, so environment variables win (ADR-0019).
        public WebApplicationBuilder UseConfigurationSources()
        {
            builder.Configuration.Sources.Clear();
            if (builder.Environment.IsDevelopment())
                builder.Configuration.AddUserSecrets(typeof(WebHostBootstrap).Assembly, optional: true);

            builder.Configuration.AddEnvironmentVariables("ASPNETCORE_");
            builder.Configuration.AddEnvironmentVariables("DOTNET_");
            builder.Configuration.AddEnvironmentVariables();
            return builder;
        }

        // A rule for one log provider outranks a general one, so Logging__Console__LogLevel__Default would lift the
        // limits. They are therefore repeated for every configured provider, last, so they win ties.
        public WebApplicationBuilder UseLoggingFilters()
        {
            foreach (var (category, level) in _categoryLimits)
                builder.Logging.AddFilter(category, level);

            builder.Services.PostConfigure<LoggerFilterOptions>(LimitEveryProvider);
            return builder;
        }
    }

    extension(IServiceCollection services)
    {
        public IServiceCollection AddPanelHost(IConfiguration configuration)
        {
            services.AddHostOptions(configuration);
            services.AddSessionKeys();
            services.AddSignIn();
            services.AddHttpForwarder();
            services.AddSingleton<HttpTransformer, ApiRequestTransformer>();
            services.AddSingleton<IApiForwarder, ApiForwarder>();
            services.AddHealthChecks().AddCheck<SessionKeysHealthCheck>("session-keys", tags: [ReadyTag]);
            services.AddProblemDetails();
            services.AddExceptionHandler<UnhandledExceptionHandler>();
            return services;
        }

        private void AddHostOptions(IConfiguration configuration)
        {
            services.AddValidatedOptions<OidcOptions, OidcOptionsValidator>(
                configuration.GetSection(OidcOptions.SectionName)
            );
            services.AddValidatedOptions<PanelOptions, PanelOptionsValidator>(
                configuration.GetSection(PanelOptions.SectionName)
            );
            services.AddValidatedOptions<ApiOptions, ApiOptionsValidator>(
                configuration.GetSection(ApiOptions.SectionName)
            );
            services.AddValidatedOptions<SessionKeysOptions, SessionKeysOptionsValidator>(
                configuration.GetSection(SessionKeysOptions.SectionName)
            );
            services.AddValidatedOptions<ProxyOptions, ProxyOptionsValidator>(
                configuration.GetSection(ProxyOptions.SectionName)
            );
        }

        private void AddValidatedOptions<TOptions, TValidator>(IConfigurationSection section)
            where TOptions : class
            where TValidator : class, IValidateOptions<TOptions>
        {
            services.AddSingleton<IValidateOptions<TOptions>, TValidator>();
            services.AddOptions<TOptions>().Bind(section).ValidateOnStart();
        }
    }

    extension(WebApplication app)
    {
        public WebApplication UsePanelHost()
        {
            app.UseTrustedProxies();
            app.UseExceptionHandler();
            app.UseMiddleware<PanelOriginMiddleware>();
            // After the panel's origin is set: it decides whether the request counts as HTTPS.
            app.UseHsts();
            app.UseSecurityHeaders();
            app.Use(PreventAuthCaching);
            app.UseRouting();
            app.UseMiddleware<CsrfMiddleware>();
            app.UseAuthentication();
            app.UseAuthorization();
            return app;
        }

        public WebApplication MapPanelHostEndpoints()
        {
            app.MapHealthEndpoints();
            app.MapAuthEndpoints();
            app.MapForwarding();
            app.MapPanelFiles();
            return app;
        }

        private void UseSecurityHeaders()
        {
            var authority = app.Services.GetRequiredService<IOptions<OidcOptions>>().Value.Authority;
            var policy = app.Environment.IsDevelopment()
                ? ContentSecurityPolicy.CreateForDevelopment(authority)
                : ContentSecurityPolicy.Create(authority);
            app.Use((context, next) => AddSecurityHeaders(policy, context, next));
        }

        private void MapHealthEndpoints()
        {
            app.MapHealthChecks("/health/live", new() { Predicate = _ => false }).RequireCsrf(CsrfCheck.None);
            app.MapHealthChecks("/health/ready", new() { Predicate = check => check.Tags.Contains(ReadyTag) })
                .RequireCsrf(CsrfCheck.None);
        }
    }

    // Set when the answer starts, because the exception handler clears the headers of a failed request.
    private static Task AddSecurityHeaders(string policy, HttpContext context, RequestDelegate next)
    {
        // UseHsts has set it already, or left it out.
        var transportSecurity = context.Response.Headers.StrictTransportSecurity;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers.StrictTransportSecurity = transportSecurity;
            context.Response.Headers.XContentTypeOptions = "nosniff";
            context.Response.Headers.ContentSecurityPolicy = policy;
            return Task.CompletedTask;
        });
        return next(context);
    }

    private static Task PreventAuthCaching(HttpContext context, RequestDelegate next)
    {
        if (context.Request.Path.StartsWithSegments(AuthPaths.Prefix))
            context.Response.Headers.CacheControl = "no-store";

        return next(context);
    }

    private static void LimitEveryProvider(LoggerFilterOptions options)
    {
        var providers = options
            .Rules.Select(rule => rule.ProviderName)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToList();
        foreach (var provider in providers)
        {
            foreach (var (category, level) in _categoryLimits)
                options.Rules.Add(new(provider, category, level, null));
        }
    }
}
