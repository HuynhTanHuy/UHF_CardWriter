namespace CareHR.UhfCardWriter.Application.Models;

/// <summary>Result of CareHR username/password login.</summary>
public sealed class CareHrLoginResult
{
    public CareHrLoginResult(bool success, string? token, string message, string? refreshToken = null)
    {
        Success = success;
        Token = token;
        RefreshToken = refreshToken;
        Message = message ?? string.Empty;
    }

    public bool Success { get; }

    /// <summary>JWT access token when <see cref="Success"/>; never log this value.</summary>
    public string? Token { get; }

    /// <summary>Renews <see cref="Token"/> when it expires; null from an API without refresh tokens. Never log this value.</summary>
    public string? RefreshToken { get; }

    public string Message { get; }

    public static CareHrLoginResult Ok(string token, string message = "Đăng nhập thành công.", string? refreshToken = null) =>
        new(true, token, message, refreshToken);

    public static CareHrLoginResult Fail(string message) =>
        new(false, null, message);
}
