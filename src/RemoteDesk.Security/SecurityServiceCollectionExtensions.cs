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
        services.AddSingleton<IAuditLog>(_ => new FileAuditLog(auditFilePath));
        services.AddSingleton<SessionPairingGuard>();
        services.AddSingleton<IConsentGate>(sp => new InteractiveConsentGate(
            promptCallback,
            sp.GetRequiredService<UnattendedAccessPolicy>(),
            sp.GetRequiredService<TimeProvider>()));
        services.AddSingleton<ISessionIndicator, SessionIndicatorService>();
        services.AddTransient<IStartSessionHandler>(sp => new StartSessionHandler(
            sp.GetRequiredService<IConsentGate>(),
            sp.GetRequiredService<ISessionIndicator>(),
            sp.GetRequiredService<ISessionRepository>(),
            sp.GetRequiredService<IAuditLog>(),
            sp.GetRequiredService<TimeProvider>())
        {
            PairingGuard = sp.GetRequiredService<SessionPairingGuard>()
        });
        return services;
    }
}
