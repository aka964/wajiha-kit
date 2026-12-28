using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Starter.Application.Common;
using Starter.Infrastructure.Persistence;

namespace Starter.IntegrationTests;

[Collection(ApiCollection.Name)]
public class DatabaseTests(ApiFixture fixture)
{
    [Fact]
    public async Task Migrations_CoverTheWholeModel()
    {
        await using var scope = fixture.Api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.False(db.Database.HasPendingModelChanges(), "The model changed without a migration.");
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task Migrations_GoDownAndUpAgain()
    {
        await using var scope = fixture.Api.Services.CreateAsyncScope();
        var connection = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GetConnectionString()!;
        var name = $"test_{Guid.NewGuid():N}";
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(new Npgsql.NpgsqlConnectionStringBuilder(connection) { Database = name }.ConnectionString)
            .UseSnakeCaseNamingConvention()
            .Options, new Nobody(), TimeProvider.System);
        try
        {
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync();
            await migrator.MigrateAsync(Migration.InitialDatabase);
            await migrator.MigrateAsync();
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private sealed class Nobody : ICaller
    {
        public Guid? UserId => null;
    }
}
