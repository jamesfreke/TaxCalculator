using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Shouldly;
using TaxCalculator.Api.Controllers;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;
using TaxCalculator.IntegrationTests.Infrastructure;

namespace TaxCalculator.IntegrationTests.Api;

[Collection(DatabaseCollection.Name)]
public sealed class AuthApiTests(DatabaseFixture database) : IDisposable
{
    private readonly ApiFactory _factory = new(database);

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401()
    {
        var response = await _factory.CreateAnonymousClient().GetAsync("/api/invoices");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Register_InvalidRequest_Returns400WithCamelCaseFields()
    {
        var response = await _factory.CreateAnonymousClient().PostAsJsonAsync("/api/auth/register",
            new { email = "nope", password = "short", firstName = "", lastName = "User", taxRegion = "Scotland" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problem!.Errors.Keys.ShouldBe(["email", "password", "firstName"], ignoreOrder: true);
    }

    [Fact]
    public async Task Register_MissingRegion_Returns400()
    {
        var response = await _factory.CreateAnonymousClient().PostAsJsonAsync("/api/auth/register",
            new { email = "a@example.com", password = "correct horse battery", firstName = "A", lastName = "B" });

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problem!.Errors.ShouldContainKey("taxRegion");
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns409()
    {
        var client = _factory.CreateAnonymousClient();
        var request = new RegisterRequest($"dup-{Guid.NewGuid():N}@example.com", "correct horse battery", "A", "B", TaxRegion.RestOfUk, null);

        (await client.PostAsJsonAsync("/api/auth/register", request, ApiFactory.Json)).EnsureSuccessStatusCode();
        var second = await client.PostAsJsonAsync("/api/auth/register", request with { Email = request.Email.ToUpperInvariant() }, ApiFactory.Json);

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await second.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.ShouldContainKey("email");
    }

    [Fact]
    public async Task Login_Refresh_Logout_Flow()
    {
        var email = $"flow-{Guid.NewGuid():N}@example.com";
        var client = _factory.CreateAnonymousClient();
        (await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest(email, "correct horse battery", "Flow", "User", TaxRegion.Scotland, [StudentLoanPlan.Plan4]), ApiFactory.Json))
            .EnsureSuccessStatusCode();

        var wrong = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "wrong password!!"));
        wrong.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "correct horse battery"));
        login.EnsureSuccessStatusCode();
        login.Headers.GetValues("Set-Cookie").Single().ShouldContain("httponly", Case.Insensitive);
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>(ApiFactory.Json);
        auth!.Profile.TaxRegion.ShouldBe(TaxRegion.Scotland);
        auth.Profile.StudentLoanPlans.ShouldBe([StudentLoanPlan.Plan4]);

        var refreshed = await client.PostAsync("/api/auth/refresh", null);
        refreshed.EnsureSuccessStatusCode();

        (await client.PostAsync("/api/auth/logout", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.PostAsync("/api/auth/refresh", null)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Profile_UpdateRegionAndPlans()
    {
        var client = await _factory.CreateSignedInClientAsync();

        var response = await client.PutAsJsonAsync("/api/profile",
            new UpdateProfileRequest("New", "Name", TaxRegion.Scotland, [StudentLoanPlan.Plan1, StudentLoanPlan.Postgraduate]), ApiFactory.Json);

        response.EnsureSuccessStatusCode();
        var profile = await client.GetFromJsonAsync<ProfileResponse>("/api/profile", ApiFactory.Json);
        profile!.TaxRegion.ShouldBe(TaxRegion.Scotland);
        profile.StudentLoanPlans.ShouldBe([StudentLoanPlan.Plan1, StudentLoanPlan.Postgraduate]);
    }
}
