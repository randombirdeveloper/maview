using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Application;

namespace RemoteDesk.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddRemoteDeskInfrastructure(
        this IServiceCollection services,
        string sqliteConnectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(sqliteConnectionString);

        services.AddSingleton<ISessionRepository>(_ => new SqliteSessionRepository(sqliteConnectionString));
        return services;
    }
}
