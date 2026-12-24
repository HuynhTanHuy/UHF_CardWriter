using CareHR.UhfCardWriter.Application.Abstractions;
using CareHR.UhfCardWriter.Infrastructure.Diagnostics;

namespace CareHR.UhfCardWriter.Infrastructure.Auth;

/// <summary>Thread-safe in-memory JWT holder (no persistence).</summary>
public sealed class InMemoryWriterAuthSession : IWriterAuthSession
{
    private readonly object _gate = new();
    private string? _token;
    private string? _refreshToken;

    public void SetToken(string token, string? refreshToken = null)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new ArgumentException("Token is required.", nameof(token));

        lock (_gate)
        {
            _token = token.Trim();
            _refreshToken = refreshToken;
        }

        AuthHttpDiag.LogAuthSession("InMemoryWriterAuthSession.SetToken", _token);
    }

    public bool TryGetToken(out string token)
    {
        lock (_gate)
        {
            if (string.IsNullOrWhiteSpace(_token))
            {
                token = string.Empty;
                return false;
            }

            token = _token;
            return true;
        }
    }

    public bool TryGetRefreshToken(out string refreshToken)
    {
        lock (_gate)
        {
            refreshToken = _refreshToken ?? string.Empty;
            return refreshToken.Length > 0;
        }
    }

    public void ClearToken()
    {
        lock (_gate)
        {
            _token = null;
            _refreshToken = null;
        }
    }

    public bool HasToken
    {
        get
        {
            lock (_gate)
                return !string.IsNullOrWhiteSpace(_token);
        }
    }
}
