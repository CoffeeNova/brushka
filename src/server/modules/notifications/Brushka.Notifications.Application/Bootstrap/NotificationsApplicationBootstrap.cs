using Brushka.Notifications.Application.Email;
using Brushka.Notifications.Contracts.Email;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Notifications.Application.Bootstrap;

public static class NotificationsApplicationBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddNotificationsApplication()
        {
            services.AddSingleton<EmailQueue>();
            services.AddSingleton<IEmailNotifications>(serviceProvider =>
                serviceProvider.GetRequiredService<EmailQueue>()
            );
            services.AddHostedService<EmailSenderWorker>();
            return services;
        }
    }
}
