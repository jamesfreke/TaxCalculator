using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TaxCalculator.Api.Infrastructure;
using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Services;

namespace TaxCalculator.Api.Controllers;

public sealed record AuthResponse(string AccessToken, DateTime AccessTokenExpiresAt, ProfileResponse Profile);

/// <summary>
/// The access token is returned in the body and kept in memory by the client. The refresh token goes in an
/// HttpOnly, SameSite=Strict cookie scoped to /api/auth so scripts can never read it.
/// </summary>
[Route("api/auth")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public sealed class AuthController(IAuthService authService) : ApiControllerBase
{
    public const string RefreshCookieName = "tc_refresh";
    private const string RefreshCookiePath = "/api/auth";

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct) =>
        SignIn(await authService.RegisterAsync(request, ct));

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct) =>
        SignIn(await authService.LoginAsync(request, ct));

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken ct)
    {
        var result = await authService.RefreshAsync(Request.Cookies[RefreshCookieName], ct);
        if (!result.IsSuccess)
        {
            Response.Cookies.Delete(RefreshCookieName, CookieOptions(DateTimeOffset.UnixEpoch));
        }
        return SignIn(result);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await authService.LogoutAsync(Request.Cookies[RefreshCookieName], ct);
        Response.Cookies.Delete(RefreshCookieName, CookieOptions(DateTimeOffset.UnixEpoch));
        return NoContent();
    }

    private IActionResult SignIn(Result<AuthResult> result) =>
        this.ToActionResult(result, auth =>
        {
            Response.Cookies.Append(RefreshCookieName, auth.RefreshToken, CookieOptions(auth.RefreshTokenExpiresAt));
            return Ok(new AuthResponse(auth.AccessToken, auth.AccessTokenExpiresAt, auth.Profile));
        });

    private static CookieOptions CookieOptions(DateTimeOffset expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = RefreshCookiePath,
        Expires = expires
    };
}
