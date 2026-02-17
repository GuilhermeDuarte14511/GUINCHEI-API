using Guinchei.Application.Common.Events;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Infrastructure.Eventing;
using Guinchei.Infrastructure.Notifications;
using Guinchei.Infrastructure.Persistence;
using Guinchei.Infrastructure.Queries;
using Guinchei.Infrastructure.Repositories;
using Guinchei.Infrastructure.Services;
using Guinchei.Infrastructure.Telemetry;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Guinchei.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not configured.");

        services.AddDbContext<GuincheiDbContext>(options =>
        {
            options.UseNpgsql(
                connectionString,
                npgsqlOptions =>
                {
                    npgsqlOptions.UseNetTopologySuite();
                    npgsqlOptions.MigrationsAssembly(typeof(GuincheiDbContext).Assembly.FullName);
                });
        });

        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddScoped<IRouteService, HaversineRouteService>();
        services.AddScoped<IEventPublisher, InMemoryEventBus>();
        services.AddSingleton<IConnectionTracker, InMemoryConnectionTracker>();
        services.AddSingleton<IRideMetrics, RideMetrics>();

        services.Configure<NotificationOptions>(configuration.GetSection(NotificationOptions.SectionName));
        var notificationOptions = configuration.GetSection(NotificationOptions.SectionName).Get<NotificationOptions>() ?? new NotificationOptions();

        if (notificationOptions.UseMock)
        {
            services.AddScoped<INotificationService, MockNotificationService>();
        }
        else
        {
            services.AddHttpClient<FcmNotificationService>();
            services.AddScoped<INotificationService, FcmNotificationService>();
        }

        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IRiderRepository, RiderRepository>();
        services.AddScoped<IDriverRepository, DriverRepository>();
        services.AddScoped<IRideRepository, RideRepository>();
        services.AddScoped<IPricingRuleRepository, PricingRepository>();
        services.AddScoped<IDriverGeoQuery, DriverGeoQuery>();

        return services;
    }
}
