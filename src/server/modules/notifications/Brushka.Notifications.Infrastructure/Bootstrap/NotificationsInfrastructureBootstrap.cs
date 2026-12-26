using Brushka.BuildingBlocks.Infrastructure.Bootstrap;
using Brushka.Notifications.Application;
using Brushka.Notifications.Application.Email;
using Brushka.Notifications.Infrastructure.Data;
using Brushka.Notifications.Infrastructure.Email;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Notifications.Infrastructure.Bootstrap;

public static class NotificationsInfrastructureBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddNotificationsInfrastructure()
        {
            services
                .AddOptions<SmtpOptions>()
                .BindConfiguration(SmtpOptions.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services.AddSingleton<IEmailTransport, MailKitEmailTransport>();
            return services.AddModuleDbContext<NotificationsDbContext>(
                NotificationsDbContext.Schema,
                NotificationsModule.Key
            );
        }
    }
}
