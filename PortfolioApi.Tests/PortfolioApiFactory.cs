using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace PortfolioApi.Tests;

public sealed class PortfolioApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public PortfolioApiFactory()
    {
        _connection.Open();
    }

    // Iedere test-client stuurt cookies mee en voegt bij schrijfacties een CSRF-token toe.
    // "new" vervangt CreateClient() voor alle tests die deze factory gebruiken.
    public new HttpClient CreateClient() =>
        CreateDefaultClient(
            new Uri("https://localhost"),
            new CsrfHandler(),
            new CookieContainerHandler());

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<PortfolioDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<PortfolioDbContext>>();

            services.AddDbContext<PortfolioDbContext>(options =>
                options.UseSqlite(_connection));

            var options = new DbContextOptionsBuilder<PortfolioDbContext>()
                .UseSqlite(_connection)
                .Options;

            using var dbContext = new PortfolioDbContext(options);
            dbContext.Database.EnsureCreated();
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _connection.Dispose();
        }

        base.Dispose(disposing);
    }
}