using TaxCalculator.Core.Domain;

namespace TaxCalculator.Core.Security;

public interface IPasswordHasher
{
    string Hash(string password);

    PasswordVerification Verify(string hash, string password);
}

public enum PasswordVerification
{
    Failed = 0,
    Success = 1,
    /// <summary>Correct, but hashed with older settings; store a fresh hash.</summary>
    SuccessRehashNeeded = 2
}

public sealed record AccessToken(string Token, DateTime ExpiresAt);

/// <summary>A new refresh token: <see cref="Token"/> goes to the client, only <see cref="Hash"/> is stored.</summary>
public sealed record GeneratedRefreshToken(string Token, byte[] Hash, DateTime ExpiresAt);

public interface ITokenService
{
    AccessToken CreateAccessToken(User user);

    GeneratedRefreshToken CreateRefreshToken();

    byte[] HashRefreshToken(string token);
}
