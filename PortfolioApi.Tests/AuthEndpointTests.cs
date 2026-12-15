using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace PortfolioApi.Tests;

public class AuthEndpointTests : IClassFixture<PortfolioApiFactory>
{
    private readonly PortfolioApiFactory _factory;
    private readonly HttpClient _client;

    public AuthEndpointTests(PortfolioApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_CreatesGastUserAndReturnsCreated()
    {
        var email = $"student-{Guid.NewGuid():N}@example.com";
        const string password = "Student123!";

        using var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { email, password });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByEmailAsync(email);

        Assert.NotNull(user);
        var roles = await userManager.GetRolesAsync(user!);
        Assert.Contains("Gast", roles);
    }

    [Fact]
    public async Task Login_WithValidCredentialsReturnsCookie()
    {
        var email = $"student-{Guid.NewGuid():N}@example.com";
        const string password = "Student123!";

        using var registration = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { email, password });

        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        using var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { email, password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Login_WithWrongPasswordReturnsUnauthorized()
    {
        var email = $"student-{Guid.NewGuid():N}@example.com";
        const string password = "Student123!";

        using var registration = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { email, password });

        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        using var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { email, password = "WrongPassword123!" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}