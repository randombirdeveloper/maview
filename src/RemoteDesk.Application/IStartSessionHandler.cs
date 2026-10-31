using RemoteDesk.Domain;

namespace RemoteDesk.Application;

public interface IStartSessionHandler
{
    Task<SessionRecord> HandleAsync(StartSessionRequest request, CancellationToken cancellationToken);
}
