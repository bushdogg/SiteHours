using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SiteHours.Infrastructure.Persistence;
using Testcontainers.MsSql;

namespace SiteHours.IntegrationTests.Infrastructure;

/// <summary>
/// Boots the real API against a throwaway SQL Server container with the schema migrated.
/// Shared by every test class in the "Api" collection, so the container starts once per test run.
/// </summary>
public sealed class SiteHoursApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _sql = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();
    public async Task InitializeAsync()
    {
        await _sql.StartAsync();

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SiteHoursDbContext>();
        await db.Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing"); // not Development, so the seeder doesn't run
        builder.UseSetting("ConnectionStrings:SiteHours", _sql.GetConnectionString());
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _sql.DisposeAsync();
        await base.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<SiteHoursApiFactory>
{
    public const string Name = "Api";
}