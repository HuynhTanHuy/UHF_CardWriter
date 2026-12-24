using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using CareHR.UhfCardWriter.Application.Abstractions;
using CareHR.UhfCardWriter.Infrastructure.Diagnostics;
using CareHR.UhfCardWriter.Infrastructure.Registration;

namespace CareHR.UhfCardWriter.Infrastructure.Auth;

/// <summary>
/// Renews the short-lived JWT through CareHR <c>POST /api/auth/refresh</c> when the API answers 401,
/// then sends the request once more, so a write batch is not interrupted by a login prompt.
/// </summary>
/// <remarks>
/// A 401 is returned to the caller only when the login session itself has ended. Connection errors while
/// renewing are thrown instead, because the session may still be valid.
/// </remarks>
public sealed class RefreshTokenHandler(CareHrCardApiOptions options, IWriterAuthSession authSession)
    : DelegatingHandler(new HttpClientHandler())
{
    // The API ends the session when a replaced refresh token is used again, so only one renewal may run at a time.
    private readonly SemaphoreSlim _renewalGate = new(1, 1);

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
            return response;

        var token = await RenewTokenAsync(request.Headers.Authorization?.Parameter, cancellationToken).ConfigureAwait(false);
        if (token is null)
            return response;

        response.Dispose();
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Returns null when the login session has ended.</summary>
    private async Task<string?> RenewTokenAsync(string? rejectedToken, CancellationToken cancellationToken)
    {
        await _renewalGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (authSession.TryGetToken(out var currentToken) && currentToken != rejectedToken)
                return currentToken;

            if (!authSession.TryGetRefreshToken(out var currentRefreshToken))
                return null;

            var url = (options.BaseUrl ?? string.Empty).Trim().TrimEnd('/') + "/api/auth/refresh";
            using var message = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(new { refreshToken = currentRefreshToken }),
                    Encoding.UTF8,
                    "application/json")
            };

            using var response = await base.SendAsync(message, cancellationToken).ConfigureAwait(false);
            AuthHttpDiag.LogHttpResult("Refresh", (int)response.StatusCode, response.ReasonPhrase, null);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return null;

            response.EnsureSuccessStatusCode();
            var text = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!CareHrLoginClient.TryParseLoginResponse(text, out var token, out var refreshToken, out _, out _) ||
                string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            authSession.SetToken(token, refreshToken);
            return token.Trim();
        }
        finally
        {
            _renewalGate.Release();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _renewalGate.Dispose();
        base.Dispose(disposing);
    }
}
