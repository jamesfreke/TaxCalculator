using TaxCalculator.Core.Domain;

namespace TaxCalculator.Core.Contracts;

public sealed record RegisterRequest(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    TaxRegion TaxRegion,
    IReadOnlyList<StudentLoanPlan>? StudentLoanPlans);

public sealed record LoginRequest(string Email, string Password);

public sealed record UpdateProfileRequest(
    string FirstName,
    string LastName,
    TaxRegion TaxRegion,
    IReadOnlyList<StudentLoanPlan>? StudentLoanPlans);

public sealed record ProfileResponse(
    string Email,
    string FirstName,
    string LastName,
    TaxRegion TaxRegion,
    IReadOnlyList<StudentLoanPlan> StudentLoanPlans);

/// <summary>Returned by the auth service; the API puts the refresh token in an HttpOnly cookie.</summary>
public sealed record AuthResult(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    ProfileResponse Profile);
