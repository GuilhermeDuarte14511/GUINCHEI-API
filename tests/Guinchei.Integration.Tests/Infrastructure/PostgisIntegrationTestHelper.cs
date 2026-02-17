using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Guinchei.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Guinchei.Integration.Tests.Infrastructure;

public static class PostgisIntegrationTestHelper
{
    public static async Task<(IContainer Container, DbContextOptions<GuincheiDbContext> Options)> StartDatabaseAsync()
    {
        var container = new ContainerBuilder()
            .WithImage("postgis/postgis:15-3.4")
            .WithEnvironment("POSTGRES_USER", "postgres")
            .WithEnvironment("POSTGRES_PASSWORD", "postgres")
            .WithEnvironment("POSTGRES_DB", "guinchei_integration")
            .WithPortBinding(5432, true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilPortIsAvailable(5432))
            .Build();

        await container.StartAsync();

        var connectionString =
            $"Host={container.Hostname};Port={container.GetMappedPublicPort(5432)};Database=guinchei_integration;Username=postgres;Password=postgres;Include Error Detail=true";

        var options = new DbContextOptionsBuilder<GuincheiDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.UseNetTopologySuite())
            .Options;

        await using var migrationContext = new GuincheiDbContext(options);
        await migrationContext.Database.MigrateAsync();

        return (container, options);
    }

    public static bool IsDockerUnavailable(Exception exception)
    {
        if (exception is DockerUnavailableException)
        {
            return true;
        }

        if (exception is AggregateException aggregateException)
        {
            return aggregateException.Flatten().InnerExceptions.Any(inner => inner is DockerUnavailableException);
        }

        return false;
    }
}
