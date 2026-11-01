using System.Globalization;
using Microsoft.Data.Sqlite;
using RemoteDesk.Application;
using RemoteDesk.Domain;

namespace RemoteDesk.Infrastructure;

internal sealed class SqliteSessionRepository(string connectionString) : ISessionRepository
{
    private const string EnsureSchemaSql = """
        PRAGMA journal_mode=WAL;
        PRAGMA busy_timeout=5000;
        CREATE TABLE IF NOT EXISTS sessions (
            session_id TEXT PRIMARY KEY,
            peer_id TEXT NOT NULL,
            peer_name TEXT NOT NULL,
            direction INTEGER NOT NULL,
            started_at TEXT NOT NULL,
            ended_at TEXT NULL,
            thumbnail_path TEXT NULL,
            thumbnail_sha256 TEXT NULL
        );
        """;

    private const string UpsertSql = """
        INSERT INTO sessions (
            session_id, peer_id, peer_name, direction, started_at, ended_at, thumbnail_path, thumbnail_sha256
        ) VALUES (
            $id, $peerId, $peerName, $direction, $startedAt, $endedAt, $thumbPath, $thumbHash
        )
        ON CONFLICT(session_id) DO UPDATE SET
            ended_at = COALESCE(excluded.ended_at, sessions.ended_at),
            thumbnail_path = COALESCE(excluded.thumbnail_path, sessions.thumbnail_path),
            thumbnail_sha256 = COALESCE(excluded.thumbnail_sha256, sessions.thumbnail_sha256);
        """;

    private volatile bool _initialized;

    public async Task SaveAsync(SessionRecord session, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(session);
        using var connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        using var command = connection.CreateCommand();
        command.CommandText = UpsertSql;
        BindSessionParameters(command, session);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<SessionRecord?> GetByIdAsync(SessionId sessionId, CancellationToken cancellationToken)
    {
        using var connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT session_id, peer_id, peer_name, direction, started_at, ended_at, thumbnail_path, thumbnail_sha256 FROM sessions WHERE session_id = $id;";
        command.Parameters.AddWithValue("$id", sessionId.ToString());
        using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadRow(reader) : null;
    }

    public async Task<IReadOnlyList<SessionRecord>> GetAllAsync(CancellationToken cancellationToken)
    {
        using var connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT session_id, peer_id, peer_name, direction, started_at, ended_at, thumbnail_path, thumbnail_sha256 FROM sessions ORDER BY started_at DESC;";
        using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var list = new List<SessionRecord>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            list.Add(ReadRow(reader));
        }

        return list;
    }

    public async Task DeleteAsync(SessionId sessionId, CancellationToken cancellationToken)
    {
        using var connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM sessions WHERE session_id = $id;";
        command.Parameters.AddWithValue("$id", sessionId.ToString());
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureInitializedAsync(connection, cancellationToken).ConfigureAwait(false);
        return connection;
    }

    private async Task EnsureInitializedAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        if (_initialized)
        {
            return;
        }

        using var schemaCmd = connection.CreateCommand();
        schemaCmd.CommandText = EnsureSchemaSql;
        await schemaCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        _initialized = true;
    }

    private static void BindSessionParameters(SqliteCommand command, SessionRecord session)
    {
        command.Parameters.AddWithValue("$id", session.Id.ToString());
        command.Parameters.AddWithValue("$peerId", session.Peer.Id.Value);
        command.Parameters.AddWithValue("$peerName", session.Peer.Name.Value);
        command.Parameters.AddWithValue("$direction", (int)session.Direction);
        command.Parameters.AddWithValue("$startedAt", session.StartedAt.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$endedAt", (object?)session.EndedAt?.ToString("O", CultureInfo.InvariantCulture) ?? DBNull.Value);
        command.Parameters.AddWithValue("$thumbPath", (object?)session.Thumbnail?.Path.Value ?? DBNull.Value);
        command.Parameters.AddWithValue("$thumbHash", (object?)session.Thumbnail?.Sha256.Value ?? DBNull.Value);
    }

    private static SessionRecord ReadRow(SqliteDataReader reader)
    {
        var id = SessionId.Parse(reader.GetString(0));
        var peer = new PeerIdentity(new PeerId(reader.GetString(1)), new PeerName(reader.GetString(2)));
        var direction = (SessionDirection)reader.GetInt32(3);
        var startedAt = DateTimeOffset.Parse(reader.GetString(4), CultureInfo.InvariantCulture);
        DateTimeOffset? endedAt = reader.IsDBNull(5)
            ? null
            : DateTimeOffset.Parse(reader.GetString(5), CultureInfo.InvariantCulture);
        var thumbnail = ReadThumbnailRef(id, reader);
        return SessionRecord.Restore(new SessionRecordSnapshot(id, peer, direction, startedAt, endedAt, thumbnail));
    }

    private static ThumbnailRef? ReadThumbnailRef(SessionId id, SqliteDataReader reader)
    {
        if (reader.IsDBNull(6) || reader.IsDBNull(7))
        {
            return null;
        }

        return new ThumbnailRef(
            id,
            new ThumbnailPath(reader.GetString(6)),
            new ThumbnailHash(reader.GetString(7)));
    }
}
