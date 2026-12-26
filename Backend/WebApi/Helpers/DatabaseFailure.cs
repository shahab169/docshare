using Npgsql;

namespace DocShare.WebApi.Helpers;

public static class DatabaseFailure
{
    public const string BusyMessage = "The server is busy right now. Wait a moment and try again.";

    /// <summary>Whether the database didn't answer in time, is starting or is shutting down, so the same request can work a moment later.</summary>
    public static bool IsTemporary(Exception? exception)
        => exception != null && (exception is TimeoutException or NpgsqlException { IsTransient: true }
            or PostgresException { SqlState: PostgresErrorCodes.AdminShutdown } || IsTemporary(exception.InnerException));
}
