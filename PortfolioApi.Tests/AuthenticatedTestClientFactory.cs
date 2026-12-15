using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace PortfolioApi.Tests;

public sealed class AuthenticatedTestClientFactory
{
    private readonly PortfolioApiFactory _factory;

    public AuthenticatedTestClientFactory(PortfolioApiFactory factory)
    {
        _factory = factory;
    }

    public async Task<HttpClient> CreateAsync(string role)
    {
        var client = _factory.CreateClient();
        var email = $"test-{Guid.NewGuid():N}@example.com";
        const string password = "Student123!";

        using var registration = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { email, password });

        if (registration.StatusCode != HttpStatusCode.Created)
        {
            var body = await registration.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                $"Test registration failed with {(int)registration.StatusCode}: {body}");
        }

        if (role != "Gast")
        {
            using var scope = _factory.Services.CreateScope();
            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<IdentityUser>>();
            var user = await userManager.FindByEmailAsync(email);

            if (user is null)
            {
                throw new InvalidOperationException("The test user was not created.");
            }

            var roleResult = await userManager.AddToRoleAsync(user, role);
            if (!roleResult.Succeeded)
            {
                var errors = string.Join("; ",
                    roleResult.Errors.Select(error => error.Description));
                throw new InvalidOperationException(
                    $"Could not assign test role '{role}': {errors}");
            }
        }

        using var login = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email, password });

        if (login.StatusCode != HttpStatusCode.OK)
        {
            var body = await login.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                $"Test login failed with {(int)login.StatusCode}: {body}");
        }

        return client;
    }
}