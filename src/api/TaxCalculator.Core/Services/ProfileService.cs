using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;

namespace TaxCalculator.Core.Services;

public sealed class ProfileService(IUserRepository users) : IProfileService
{
    public async Task<Result<ProfileResponse>> GetAsync(int userId, CancellationToken ct = default) =>
        await users.GetByIdAsync(userId, ct) is { } user
            ? ToResponse(user)
            : Error.NotFound("User");

    public async Task<Result<ProfileResponse>> UpdateAsync(int userId, UpdateProfileRequest request, CancellationToken ct = default)
    {
        if (await users.GetByIdAsync(userId, ct) is null)
        {
            return Error.NotFound("User");
        }

        await users.UpdateProfileAsync(userId, request with
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            StudentLoanPlans = (request.StudentLoanPlans ?? []).Distinct().ToList()
        }, ct);

        return await GetAsync(userId, ct);
    }

    internal static ProfileResponse ToResponse(User user) =>
        new(user.Email, user.FirstName, user.LastName, user.TaxRegion, user.StudentLoanPlans);
}
