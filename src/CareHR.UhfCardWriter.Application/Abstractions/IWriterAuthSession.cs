namespace CareHR.UhfCardWriter.Application.Abstractions;

/// <summary>
/// In-memory CareHR JWT session for API calls (set by Writer LoginForm).
/// Tokens are never persisted to disk or config.
/// </summary>
public interface IWriterAuthSession
{
    void SetToken(string token, string? refreshToken = null);

    bool TryGetToken(out string token);

    bool TryGetRefreshToken(out string refreshToken);

    void ClearToken();

    bool HasToken { get; }
}
