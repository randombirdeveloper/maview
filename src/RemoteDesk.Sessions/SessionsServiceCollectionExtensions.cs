using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Sessions.Abstractions;
using RemoteDesk.Sessions.Catalog;
using RemoteDesk.Sessions.Thumbnails;

namespace RemoteDesk.Sessions;

public static class SessionsServiceCollectionExtensions
{
    public static IServiceCollection AddRemoteDeskSessions(
        this IServiceCollection services,
        string appDataDirectory)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(appDataDirectory);

        services.AddSingleton(_ => new ThumbnailPathResolver(appDataDirectory));
        services.AddSingleton<IThumbnailStore, ThumbnailStore>();
        services.AddSingleton<ISessionCatalog, SessionCatalog>();
        return services;
    }
}
