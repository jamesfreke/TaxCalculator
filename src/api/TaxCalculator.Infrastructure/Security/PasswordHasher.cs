using Microsoft.AspNetCore.Identity;
using TaxCalculator.Core.Security;
using IdentityHasher = Microsoft.AspNetCore.Identity.PasswordHasher<object>;

namespace TaxCalculator.Infrastructure.Security;

/// <summary>ASP.NET Core Identity's PBKDF2 hasher, without the rest of Identity or EF Core.</summary>
public sealed class PasswordHasher : Core.Security.IPasswordHasher
{
    private static readonly object User = new();
    private readonly IdentityHasher _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(User, password);

    public PasswordVerification Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(User, hash, password) switch
        {
            PasswordVerificationResult.Success => PasswordVerification.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordVerification.SuccessRehashNeeded,
            _ => PasswordVerification.Failed
        };
}
