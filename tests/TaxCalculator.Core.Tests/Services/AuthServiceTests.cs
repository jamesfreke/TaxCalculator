using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Shouldly;
using TaxCalculator.Core.Common;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.Core.Repositories;
using TaxCalculator.Core.Security;
using TaxCalculator.Core.Services;

namespace TaxCalculator.Core.Tests.Services;

public class AuthServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);
    private static readonly byte[] TokenHash = [1, 2, 3];

    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IRefreshTokenRepository _refreshTokens = Substitute.For<IRefreshTokenRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly AuthService _service;

    private static readonly User ExistingUser =
        new(7, "jo@example.com", "stored-hash", "Jo", "Bloggs", TaxRegion.RestOfUk, [StudentLoanPlan.Plan2]);

    public AuthServiceTests()
    {
        _hasher.Hash(Arg.Any<string>()).Returns(ci => $"hashed:{ci.Arg<string>()}");
        _tokens.CreateAccessToken(Arg.Any<User>()).Returns(new AccessToken("access", Now.AddMinutes(15)));
        _tokens.CreateRefreshToken().Returns(new GeneratedRefreshToken("refresh", [9, 9], Now.AddDays(14)));
        _tokens.HashRefreshToken("presented").Returns(TokenHash);
        _service = new AuthService(_users, _refreshTokens, _hasher, _tokens, new FakeTimeProvider(Now));
    }

    [Fact]
    public async Task Register_EmailTaken_Conflict()
    {
        _users.EmailExistsAsync("jo@example.com").Returns(true);

        var result = await _service.RegisterAsync(new RegisterRequest(" Jo@Example.com ", "password1234", "Jo", "Bloggs", TaxRegion.RestOfUk, null));

        result.Error!.Type.ShouldBe(ErrorType.Conflict);
        await _users.DidNotReceiveWithAnyArgs().CreateAsync(default!);
    }

    [Fact]
    public async Task Register_StoresNormalisedUserWithHashedPassword_AndIssuesTokens()
    {
        _users.CreateAsync(Arg.Any<User>()).Returns(42);

        var result = await _service.RegisterAsync(new RegisterRequest(
            " Jo@Example.com ", "password1234", " Jo ", " Bloggs ", TaxRegion.Scotland,
            [StudentLoanPlan.Plan4, StudentLoanPlan.Plan4]));

        await _users.Received(1).CreateAsync(Arg.Is<User>(u =>
            u.Email == "jo@example.com" &&
            u.PasswordHash == "hashed:password1234" &&
            u.FirstName == "Jo" && u.LastName == "Bloggs" &&
            u.TaxRegion == TaxRegion.Scotland &&
            u.StudentLoanPlans.SequenceEqual(new[] { StudentLoanPlan.Plan4 })));
        await _refreshTokens.Received(1).CreateAsync(42, Arg.Is<byte[]>(h => h.SequenceEqual(new byte[] { 9, 9 })), Now.AddDays(14));
        result.Value.AccessToken.ShouldBe("access");
        result.Value.RefreshToken.ShouldBe("refresh");
        result.Value.Profile.Email.ShouldBe("jo@example.com");
    }

    [Fact]
    public async Task Login_UnknownEmail_Unauthorized()
    {
        var result = await _service.LoginAsync(new LoginRequest("nobody@example.com", "whatever"));

        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
    }

    [Fact]
    public async Task Login_WrongPassword_Unauthorized()
    {
        _users.GetByEmailAsync("jo@example.com").Returns(ExistingUser);
        _hasher.Verify("stored-hash", "wrong").Returns(PasswordVerification.Failed);

        var result = await _service.LoginAsync(new LoginRequest("JO@example.com", "wrong"));

        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
        await _refreshTokens.DidNotReceiveWithAnyArgs().CreateAsync(default, default!, default);
    }

    [Fact]
    public async Task Login_Success_RecordsLoginAndIssuesTokens()
    {
        _users.GetByEmailAsync("jo@example.com").Returns(ExistingUser);
        _hasher.Verify("stored-hash", "right").Returns(PasswordVerification.Success);

        var result = await _service.LoginAsync(new LoginRequest("jo@example.com", "right"));

        result.IsSuccess.ShouldBeTrue();
        await _users.Received(1).RecordLoginAsync(7);
        await _users.DidNotReceiveWithAnyArgs().UpdatePasswordHashAsync(default, default!);
    }

    [Fact]
    public async Task Login_OutdatedHash_IsUpgraded()
    {
        _users.GetByEmailAsync("jo@example.com").Returns(ExistingUser);
        _hasher.Verify("stored-hash", "right").Returns(PasswordVerification.SuccessRehashNeeded);

        await _service.LoginAsync(new LoginRequest("jo@example.com", "right"));

        await _users.Received(1).UpdatePasswordHashAsync(7, "hashed:right");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Refresh_NoToken_Unauthorized(string? token)
    {
        (await _service.RefreshAsync(token)).Error!.Type.ShouldBe(ErrorType.Unauthorized);
    }

    [Fact]
    public async Task Refresh_UnknownToken_Unauthorized()
    {
        (await _service.RefreshAsync("presented")).Error!.Type.ShouldBe(ErrorType.Unauthorized);
    }

    [Fact]
    public async Task Refresh_ExpiredToken_Unauthorized()
    {
        _refreshTokens.GetByHashAsync(TokenHash).Returns(new RefreshToken(1, 7, Now.AddSeconds(-1), null));

        (await _service.RefreshAsync("presented")).Error!.Type.ShouldBe(ErrorType.Unauthorized);
    }

    [Fact]
    public async Task Refresh_ReusedRevokedToken_RevokesAllSessions()
    {
        _refreshTokens.GetByHashAsync(TokenHash).Returns(new RefreshToken(1, 7, Now.AddDays(1), Now.AddHours(-1)));

        var result = await _service.RefreshAsync("presented");

        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
        await _refreshTokens.Received(1).RevokeAllForUserAsync(7, Now);
    }

    [Fact]
    public async Task Refresh_ValidToken_RotatesToken()
    {
        _refreshTokens.GetByHashAsync(TokenHash).Returns(new RefreshToken(1, 7, Now.AddDays(1), null));
        _users.GetByIdAsync(7).Returns(ExistingUser);

        var result = await _service.RefreshAsync("presented");

        result.IsSuccess.ShouldBeTrue();
        await _refreshTokens.Received(1).RevokeAsync(1, Now);
        await _refreshTokens.Received(1).CreateAsync(7, Arg.Any<byte[]>(), Now.AddDays(14));
    }

    [Fact]
    public async Task Logout_RevokesActiveToken()
    {
        _refreshTokens.GetByHashAsync(TokenHash).Returns(new RefreshToken(1, 7, Now.AddDays(1), null));

        await _service.LogoutAsync("presented");

        await _refreshTokens.Received(1).RevokeAsync(1, Now);
    }

    [Fact]
    public async Task Logout_NoToken_DoesNothing()
    {
        await _service.LogoutAsync(null);

        await _refreshTokens.DidNotReceiveWithAnyArgs().GetByHashAsync(default!);
    }
}
