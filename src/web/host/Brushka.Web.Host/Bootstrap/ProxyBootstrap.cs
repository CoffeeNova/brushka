using Brushka.Web.Host.Configuration;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace Brushka.Web.Host.Bootstrap;

internal static class ProxyBootstrap
{
    extension(WebApplication app)
    {
        public void UseTrustedProxies()
        {
            var networks = app.Services.GetRequiredService<IOptions<ProxyOptions>>().Value.TrustedNetworks;
            if (networks.Count == 0)
                return;

            var parsed = networks.Select(System.Net.IPNetwork.Parse).ToList();
            if (parsed.Any(network => network.PrefixLength == 0))
                app.Logger.LogWarning("A trusted proxy network accepts every address in its IP family.");

            app.UseForwardedHeaders(CreateForwardedHeadersOptions(parsed));
        }
    }

    private static ForwardedHeadersOptions CreateForwardedHeadersOptions(IReadOnlyList<System.Net.IPNetwork> networks)
    {
        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor,
            ForwardLimit = 1,
        };
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        foreach (var network in networks)
            options.KnownIPNetworks.Add(network);

        return options;
    }
}
