using Microsoft.Extensions.Logging;

namespace Syrinxia.Api.Security;

public static partial class SecurityAuditLog
{
    // ── Authentication ──────────────────────────────────────────────────────

    [LoggerMessage(EventId = 1001, Level = LogLevel.Information,
        Message = "authn_login_success:{UserId} | User {UserId} logged in successfully")]
    public static partial void LoginSuccess(ILogger logger, Guid userId);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Warning,
        Message = "authn_login_fail:{Username} | Login failed for '{Username}'")]
    public static partial void LoginFail(ILogger logger, string username);

    [LoggerMessage(EventId = 1003, Level = LogLevel.Warning,
        Message = "authn_login_lock:{Username},{Reason} | Account '{Username}' locked ({Reason})")]
    public static partial void LoginLock(ILogger logger, string username, string reason);

    // ── Session ─────────────────────────────────────────────────────────────

    [LoggerMessage(EventId = 3001, Level = LogLevel.Information,
        Message = "session_expired:{UserId},logout | User {UserId} logged out")]
    public static partial void SessionLogout(ILogger logger, string userId);

    // ── User management ─────────────────────────────────────────────────────

    [LoggerMessage(EventId = 4001, Level = LogLevel.Warning,
        Message = "user_created:{UserId} | New user {UserId} registered (username: {Username})")]
    public static partial void UserCreated(ILogger logger, string userId, string username);

    // ── File uploads ────────────────────────────────────────────────────────

    [LoggerMessage(EventId = 5001, Level = LogLevel.Information,
        Message = "upload_complete:{UserId},{Filename},{ContentType} | User {UserId} uploaded '{Filename}' ({ContentType}, {FileSizeBytes} bytes)")]
    public static partial void UploadComplete(ILogger logger, Guid userId, string filename, string contentType, long fileSizeBytes);

    [LoggerMessage(EventId = 5002, Level = LogLevel.Information,
        Message = "upload_delete:{UserId},{FileId} | User {UserId} deleted file {FileId}")]
    public static partial void UploadDelete(ILogger logger, Guid userId, Guid fileId);
}
