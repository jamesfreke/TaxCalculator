using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaxCalculator.Api.Controllers;
using TaxCalculator.Core.Contracts;
using TaxCalculator.Core.Domain;

namespace TaxCalculator.IntegrationTests.Infrastructure;

public sealed class ApiFactory(DatabaseFixture database) : WebApplicationFactory<Program>
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:TaxCalculator", database.ConnectionString);
        builder.UseSetting("Jwt:SigningKey", "integration-tests-signing-key-that-is-long-enough");
        builder.UseSetting("RateLimits:AuthPerMinute", "10000");
        builder.UseSetting("RateLimits:EstimatePerMinute", "10000");
    }

    /// <summary>HTTPS so the Secure refresh cookie is sent back, with cookies kept between requests.</summary>
    public HttpClient CreateAnonymousClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });

    public async Task<HttpClient> CreateSignedInClientAsync(TaxRegion region = TaxRegion.RestOfUk, params StudentLoanPlan[] plans)
    {
        var client = CreateAnonymousClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            $"user-{Guid.NewGuid():N}@example.com", "correct horse battery", "Test", "User", region, plans), Json);
        response.EnsureSuccessStatusCode();

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }
}
