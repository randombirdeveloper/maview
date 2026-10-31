using Microsoft.Extensions.DependencyInjection;
using RemoteDesk.Application;
using RemoteDesk.Security.Audit;
using RemoteDesk.Security.Consent;
using RemoteDesk.Security.Indicator;
using RemoteDesk.Security.Pairing;

namespace RemoteDesk.Security;

public static class SecurityServiceCollectionExtensions
{
    public static IServiceCollection AddRemoteDeskSecurity(
        this IServiceCollection services,
        string auditFilePath,
        Func<ConsentPrompt, CancellationToken, Task<ConsentDecision>> promptCallback)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(auditFilePath);
        ArgumentNullException.ThrowIfNull(promptCallback);

        services.AddSingleton<UnattendedAccessPolicy>();
        services.AddSingleton<PairingCodeGenerator>();
        services.AddSingleton<PairingCodeValidator>();
        services.AddSingleton<IConsentGate>(sp => new InteractiveConsentGate(
            promptCallback,
            sp.GetRequiredService<UnattendedAccessPolicy>(),
            sp.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IAuditLog>(_ => new FileAuditLog(auditFilePath));
        services.AddSingleton<ISessionIndicator, SessionIndicatorService>();
        services.AddTransient<IStartSessionHandler, StartSessionHandler>();
        return services;
    }
}
