using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Security.Consent;

namespace RemoteDesk.Input;

public static class InputServiceCollectionExtensions
{
    public static IServiceCollection AddRemoteDeskInput(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IInputInjector>(sp =>
            new GuardedInputInjector(sp.GetRequiredService<IConsentGate>()));
        return services;
    }
}
