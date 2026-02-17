using System.Text;
using Guinchei.Application;
using Guinchei.Application.Common.Events;
using Guinchei.Application.Common.Telemetry;
using Guinchei.Application.Dispatch;
using Guinchei.Application.Rides.Events;
using Guinchei.Infrastructure;
using Guinchei.Infrastructure.Eventing;
using Guinchei.Infrastructure.Persistence;
using Guinchei.Worker;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<DispatchOptions>(builder.Configuration.GetSection(DispatchOptions.SectionName));

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("Guinchei.Worker"))
    .WithTracing(tracing =>
    {
        tracing
            .AddHttpClientInstrumentation()
            .AddConsoleExporter();
    })
    .WithMetrics(metrics =>
    {
        metrics
            .AddHttpClientInstrumentation()
            .AddMeter(TelemetryMeters.Rides)
            .AddConsoleExporter();
    });

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<DispatchBackgroundService>();
builder.Services.AddScoped<PushNotificationEventHandler>();
builder.Services.AddScoped<IEventHandler<RideOfferedIntegrationEvent>>(serviceProvider => serviceProvider.GetRequiredService<PushNotificationEventHandler>());
builder.Services.AddScoped<IEventHandler<RideExpiredIntegrationEvent>>(serviceProvider => serviceProvider.GetRequiredService<PushNotificationEventHandler>());

builder.Services.AddSerilog(configuration =>
{
    configuration
        .Enrich.FromLogContext()
        .WriteTo.Console();
});

var host = builder.Build();

var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Migration");
var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
await ApplyMigrationsWithRetryAsync(host.Services, logger, lifetime.ApplicationStopping);

await host.RunAsync();

static async Task ApplyMigrationsWithRetryAsync(
    IServiceProvider services,
    Microsoft.Extensions.Logging.ILogger logger,
    CancellationToken cancellationToken)
{
    const int maxAttempts = 20;

    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            await DatabaseInitializer.MigrateAsync(services, cancellationToken);
            logger.LogInformation("Migrações do banco aplicadas com sucesso na inicialização do worker.");
            return;
        }
        catch (Exception exception) when (attempt < maxAttempts)
        {
            logger.LogWarning(
                exception,
                "Falha ao aplicar migrações (tentativa {Attempt}/{MaxAttempts}). Nova tentativa em 3 segundos.",
                attempt,
                maxAttempts);
            await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
        }
    }

    throw new InvalidOperationException("Não foi possível aplicar as migrações do banco após múltiplas tentativas.");
}
