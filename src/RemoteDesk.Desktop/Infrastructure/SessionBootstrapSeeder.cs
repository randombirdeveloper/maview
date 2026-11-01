using RemoteDesk.Domain;
using RemoteDesk.Localization.Keys;
using RemoteDesk.Sessions.Retention;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class SessionBootstrapSeeder(DesktopAppServices services)
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await services.ExtensionBootstrapper.EnsureLoadedAsync(cancellationToken).ConfigureAwait(true);
        await services.RetentionSweeper.SweepExpiredAsync(RetentionPolicy.Default, cancellationToken).ConfigureAwait(true);
        var existing = await services.SessionCatalog.ListAsync(cancellationToken).ConfigureAwait(true);
        if (existing.Count > 0)
        {
            await CloseOrphanedSessionsAsync(existing, cancellationToken).ConfigureAwait(true);
        }
    }

    private async Task CloseOrphanedSessionsAsync(
        IReadOnlyList<SessionRecord> existing,
        CancellationToken cancellationToken)
    {
        var now = services.TimeProvider.GetUtcNow();
        foreach (var session in existing)
        {
            var modified = false;
            if (session.IsActive && services.SessionIndicator.ActivePeerName is null)
            {
                session.End(now);
                modified = true;
            }

            if (await TryUpgradeSyntheticThumbnailAsync(session, cancellationToken).ConfigureAwait(true) || modified)
            {
                await services.SessionRepository.SaveAsync(session, cancellationToken).ConfigureAwait(true);
            }
        }
    }

    private async Task<bool> TryUpgradeSyntheticThumbnailAsync(
        SessionRecord session,
        CancellationToken cancellationToken)
    {
        if (session.Thumbnail is null || !services.Preferences.GetFlag(CommonKeys.OptionCaptureThumbnail, true))
        {
            return false;
        }

        var existingThumb = await services.ThumbnailStore.ReadVerifiedAsync(session.Id, cancellationToken).ConfigureAwait(true);
        if (!existingThumb.IsPlaceholder && !IsSyntheticFramePayload(existingThumb.Payload.Span))
        {
            return false;
        }

        using var frame = await services.FrameSource.CaptureFrameAsync(session.Id, cancellationToken).ConfigureAwait(true);
        if (IsSyntheticFrame(frame.Memory.Span))
        {
            return false;
        }

        var thumb = await services.ThumbnailStore.SaveAsync(session.Id, frame.Memory, cancellationToken).ConfigureAwait(true);
        services.ThumbnailCache.CacheThumbnail(session.Id, frame.Memory.Length);
        session.AttachThumbnail(thumb);
        return true;
    }

    private static bool IsSyntheticFramePayload(ReadOnlySpan<byte> payload) =>
        payload.Length >= 8 + (320 * 180 * 4) && IsSyntheticFrame(payload.Slice(8, 320 * 180 * 4));

    private static bool IsSyntheticFrame(ReadOnlySpan<byte> bgra)
    {
        const int sidebarOffset = ((80 * 320) + 40) * 4;
        const int taskbarOffset = ((175 * 320) + 200) * 4;
        return bgra.Length >= (320 * 180 * 4) &&
               bgra[sidebarOffset] == 38 && bgra[sidebarOffset + 1] == 41 && bgra[sidebarOffset + 2] == 48 &&
               bgra[taskbarOffset] == 24 && bgra[taskbarOffset + 1] == 26 && bgra[taskbarOffset + 2] == 32;
    }
}
