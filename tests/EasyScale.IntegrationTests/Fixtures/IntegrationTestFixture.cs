using EasyScale.Api.Data;
using EasyScale.Api.Models.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EasyScale.IntegrationTests.Fixtures;

public sealed class IntegrationTestFixture : IAsyncLifetime
{
    public const string ConnectionStringVariable = "EASYSCALE_TEST_CONNECTION";

    private const string DefaultConnectionString =
        "Host=localhost;Port=5432;Database=easyscale_test;Username=easyscale;Password=easyscale";

    private readonly WebApplicationFactory<Program> _factory;

    public IntegrationTestFixture()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable)
            ?? DefaultConnectionString;

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Postgres"] = connectionString,
                });
            });
        });
    }

    public IServiceProvider Services => _factory.Services;

    public HttpClient CreateClient() => _factory.CreateClient();

    public async Task InitializeAsync()
    {
        _ = _factory.Services;
        await ResetDatabaseAsync();
    }

    public async Task ResetDatabaseAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await dbContext.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE task_items, projects, workspace_members, workspaces, users CASCADE;");
    }

    public async Task<User> SeedUserAsync(string email = "assignee@easyscale.test", string displayName = "Assignee")
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = User.Create(email, displayName, "seeded-password-hash", TimeProvider.System.GetUtcNow());

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        return user;
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();
}
