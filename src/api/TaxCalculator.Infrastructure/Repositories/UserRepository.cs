using Dapper;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;
using TaxCalculator.Infrastructure.Data;

namespace TaxCalculator.Infrastructure.Repositories;

public sealed class UserRepository(ISqlConnectionFactory connections) : IUserRepository
{
    private const string SelectUser = """
        SELECT UserId, Email, PasswordHash, FirstName, LastName, TaxRegion
        FROM dbo.Users
        """;

    public Task<User?> GetByIdAsync(int userId, CancellationToken ct = default) =>
        GetAsync($"{SelectUser} WHERE UserId = @UserId;", new { UserId = userId }, ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        GetAsync($"{SelectUser} WHERE Email = @Email;", new { Email = email }, ct);

    public async Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Users WHERE Email = @Email) THEN 1 ELSE 0 END AS BIT);",
            new { Email = email }, cancellationToken: ct));
    }

    public async Task<int> CreateAsync(User user, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);

        var userId = await connection.ExecuteScalarAsync<int>(new CommandDefinition("""
            INSERT dbo.Users (Email, PasswordHash, FirstName, LastName, TaxRegion)
            OUTPUT INSERTED.UserId
            VALUES (@Email, @PasswordHash, @FirstName, @LastName, @TaxRegion);
            """,
            new { user.Email, user.PasswordHash, user.FirstName, user.LastName, TaxRegion = DbCodes.From(user.TaxRegion) },
            transaction, cancellationToken: ct));

        await InsertPlansAsync(connection, transaction, userId, user.StudentLoanPlans, ct);
        await transaction.CommitAsync(ct);
        return userId;
    }

    public async Task UpdateProfileAsync(int userId, UpdateProfileRequest profile, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);

        await connection.ExecuteAsync(new CommandDefinition("""
            UPDATE dbo.Users
            SET FirstName = @FirstName, LastName = @LastName, TaxRegion = @TaxRegion, UpdatedAt = SYSUTCDATETIME()
            WHERE UserId = @UserId;

            DELETE dbo.UserStudentLoanPlans WHERE UserId = @UserId;
            """,
            new { UserId = userId, profile.FirstName, profile.LastName, TaxRegion = DbCodes.From(profile.TaxRegion) },
            transaction, cancellationToken: ct));

        await InsertPlansAsync(connection, transaction, userId, profile.StudentLoanPlans ?? [], ct);
        await transaction.CommitAsync(ct);
    }

    public async Task UpdatePasswordHashAsync(int userId, string passwordHash, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE dbo.Users SET PasswordHash = @PasswordHash, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @UserId;",
            new { UserId = userId, PasswordHash = passwordHash }, cancellationToken: ct));
    }

    public async Task RecordLoginAsync(int userId, CancellationToken ct = default)
    {
        await using var connection = await connections.OpenAsync(ct);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE dbo.Users SET LastLoginAt = SYSUTCDATETIME() WHERE UserId = @UserId;",
            new { UserId = userId }, cancellationToken: ct));
    }

    private async Task<User?> GetAsync(string userSql, object parameters, CancellationToken ct)
    {
        await using var connection = await connections.OpenAsync(ct);
        var row = await connection.QuerySingleOrDefaultAsync<UserRow>(new CommandDefinition(userSql, parameters, cancellationToken: ct));
        if (row is null)
        {
            return null;
        }

        var plans = await connection.QueryAsync<byte>(new CommandDefinition(
            "SELECT StudentLoanPlanId FROM dbo.UserStudentLoanPlans WHERE UserId = @UserId ORDER BY StudentLoanPlanId;",
            new { row.UserId }, cancellationToken: ct));

        return new User(row.UserId, row.Email, row.PasswordHash, row.FirstName, row.LastName,
            DbCodes.ToTaxRegion(row.TaxRegion), plans.Select(p => (StudentLoanPlan)p).ToList());
    }

    private static Task InsertPlansAsync(
        System.Data.Common.DbConnection connection,
        System.Data.Common.DbTransaction transaction,
        int userId,
        IEnumerable<StudentLoanPlan> plans,
        CancellationToken ct) =>
        connection.ExecuteAsync(new CommandDefinition(
            "INSERT dbo.UserStudentLoanPlans (UserId, StudentLoanPlanId) VALUES (@UserId, @StudentLoanPlanId);",
            plans.Distinct().Select(p => new { UserId = userId, StudentLoanPlanId = (byte)p }).ToList(),
            transaction, cancellationToken: ct));

    private sealed class UserRow
    {
        public int UserId { get; init; }
        public string Email { get; init; } = "";
        public string PasswordHash { get; init; } = "";
        public string FirstName { get; init; } = "";
        public string LastName { get; init; } = "";
        public string TaxRegion { get; init; } = "";
    }
}
