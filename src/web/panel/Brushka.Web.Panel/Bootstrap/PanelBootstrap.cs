using Brushka.Web.Panel.Api;

namespace Brushka.Web.Panel.Bootstrap;

internal static class PanelBootstrap
{
    private static readonly TimeSpan _requestTimeout = TimeSpan.FromSeconds(30);

    extension(IServiceCollection services)
    {
        public IServiceCollection AddPanel(string baseAddress)
        {
            services.AddApi(baseAddress);
            return services;
        }

        private void AddApi(string baseAddress)
        {
            services.AddTransient<CsrfHandler>();
            services
                .AddHttpClient<IApiClient, ApiClient>(client =>
                {
                    client.BaseAddress = new Uri(baseAddress);
                    client.Timeout = _requestTimeout;
                })
                .AddHttpMessageHandler<CsrfHandler>();
        }
    }
}
