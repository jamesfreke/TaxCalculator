using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;
using TaxCalculator.Core.Security;

namespace TaxCalculator.Core.Services;

public sealed class AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    TimeProvider timeProvider) : IAuthService
{
    private static readonly Error InvalidCredentials = Error.Unauthorized("Email or password is incorrect.");
    private static readonly Error InvalidSession = Error.Unauthorized("Your session has expired. Please sign in again.");

    public async Task<Result<AuthResult>> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var email = Text.NormaliseEmail(request.Email);
        if (await users.EmailExistsAsync(email, ct))
        {
            return Error.Conflict("email", "An account with this email already exists.");
        }

        var user = new User(
            UserId: 0,
            email,
            passwordHasher.Hash(request.Password),
            request.FirstName.Trim(),
            request.LastName.Trim(),
            request.TaxRegion,
            (request.StudentLoanPlans ?? []).Distinct().ToList());

        var userId = await users.CreateAsync(user, ct);
        return await IssueTokensAsync(user with { UserId = userId }, ct);
    }

    public async Task<Result<AuthResult>> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync(Text.NormaliseEmail(request.Email), ct);
        if (user is null)
        {
            return InvalidCredentials;
        }

        var verification = passwordHasher.Verify(user.PasswordHash, request.Password);
        if (verification == PasswordVerification.Failed)
        {
            return InvalidCredentials;
        }

        if (verification == PasswordVerification.SuccessRehashNeeded)
        {
            await users.UpdatePasswordHashAsync(user.UserId, passwordHasher.Hash(request.Password), ct);
        }

        await users.RecordLoginAsync(user.UserId, ct);
        return await IssueTokensAsync(user, ct);
    }

    public async Task<Result<AuthResult>> RefreshAsync(string? refreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return InvalidSession;
        }

        var stored = await refreshTokens.GetByHashAsync(tokenService.HashRefreshToken(refreshToken), ct);
        if (stored is null)
        {
            return InvalidSession;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (stored.RevokedAt is not null)
        {
            // A rotated token being replayed suggests it was stolen: end every session for this user.
            await refreshTokens.RevokeAllForUserAsync(stored.UserId, now, ct);
            return InvalidSession;
        }

        if (stored.ExpiresAt <= now)
        {
            return InvalidSession;
        }

        var user = await users.GetByIdAsync(stored.UserId, ct);
        if (user is null)
        {
            return InvalidSession;
        }

        await refreshTokens.RevokeAsync(stored.RefreshTokenId, now, ct);
        return await IssueTokensAsync(user, ct);
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var stored = await refreshTokens.GetByHashAsync(tokenService.HashRefreshToken(refreshToken), ct);
        if (stored is { RevokedAt: null })
        {
            await refreshTokens.RevokeAsync(stored.RefreshTokenId, timeProvider.GetUtcNow().UtcDateTime, ct);
        }
    }

    private async Task<AuthResult> IssueTokensAsync(User user, CancellationToken ct)
    {
        var accessToken = tokenService.CreateAccessToken(user);
        var refreshToken = tokenService.CreateRefreshToken();
        await refreshTokens.CreateAsync(user.UserId, refreshToken.Hash, refreshToken.ExpiresAt, ct);

        return new AuthResult(
            accessToken.Token,
            accessToken.ExpiresAt,
            refreshToken.Token,
            refreshToken.ExpiresAt,
            ProfileService.ToResponse(user));
    }
}
