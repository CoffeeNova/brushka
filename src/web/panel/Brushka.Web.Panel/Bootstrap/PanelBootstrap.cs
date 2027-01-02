using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.Features.Devices;
using Brushka.Web.Panel.Features.Family;
using Brushka.Web.Panel.Features.Rules;
using Brushka.Web.Panel.Session;
using Brushka.Web.Panel.Ui;

namespace Brushka.Web.Panel.Bootstrap;

internal static class PanelBootstrap
{
    private static readonly TimeSpan _requestTimeout = TimeSpan.FromSeconds(30);

    extension(IServiceCollection services)
    {
        public IServiceCollection AddPanel(string baseAddress)
        {
            services.AddApi(baseAddress);
            services.AddSession();
            services.AddCurrentFamily();
            services.AddFamily();
            services.AddDevices();
            services.AddRules();
            services.AddScoped<IBrowserHistory, BrowserHistory>();
            services.AddSingleton(TimeProvider.System);
            services.AddLocalization();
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
                .AddHttpMessageHandler<CsrfHandler>()
                // The default logging writes the address of every request.
                .RemoveAllLoggers();
        }

        private void AddSession()
        {
            services.AddSingleton<ISessionState, SessionState>();
            services.AddSingleton(provider => (ISessionStatusWriter)provider.GetRequiredService<ISessionState>());
            services.AddSingleton(provider => (ISessionLossListener)provider.GetRequiredService<ISessionState>());
            services.AddScoped<ISessionStarter, SessionStarter>();
            services.AddScoped<ISignInPages, SignInPages>();
        }

        private void AddCurrentFamily() => services.AddSingleton<IParentFamily, ParentFamily>();

        private void AddFamily()
        {
            services.AddSingleton<ITimeZones, BrowserTimeZones>();
            services.AddTransient<IFamilyClient, FamilyClient>();
        }

        private void AddDevices() => services.AddTransient<IDeviceClient, DeviceClient>();

        private void AddRules()
        {
            services.AddTransient<IRulesClient, RulesClient>();
            services.AddSingleton<IDurationText, DurationText>();
            services.AddSingleton<IDayNames, DayNames>();
            services.AddSingleton<ISavedLimit, SavedLimit>();
        }
    }
}
