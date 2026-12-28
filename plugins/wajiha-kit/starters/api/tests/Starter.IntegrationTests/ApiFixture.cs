using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Starter.Application.Auth;
using Starter.Domain.Users;
using Starter.Infrastructure;
using Starter.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Starter.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}

/// <summary>
/// The real API on a real PostgreSQL, with a database made for this run. The server is a container (Docker must be
/// running), or the one <c>TEST_POSTGRES</c> names: a connection string whose user may create databases. Never a live one.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    public const string AdminUsername = "admin";
    public const string ViewerUsername = "viewer";
    public const string Password = "test-only-password";

    private readonly string _database = $"test_{Guid.NewGuid():N}";
    private PostgreSqlContainer? _container;
    private string _server = "";

    public WebApplicationFactory<Program> Api { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        _server = Environment.GetEnvironmentVariable("TEST_POSTGRES") ?? await StartContainerAsync();
        await RunOnServerAsync($"CREATE DATABASE {_database}");
        Api = CreateApi();

        await using var scope = Api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().Hash(Password);
        db.Users.Add(User.Register(ViewerUsername, "Viewer", Roles.Viewer, hash, DateTimeOffset.UtcNow));
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await Api.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
        else
        {
            await RunOnServerAsync($"DROP DATABASE {_database} WITH (FORCE)");
        }
    }

    /// <summary>
    /// The API on this run's database, with a few settings changed. <paramref name="clock"/> moves its clock: what an API
    /// two weeks behind issues is two weeks old for <see cref="Api"/>.
    /// </summary>
    public WebApplicationFactory<Program> CreateApi(TimeSpan clock = default, params (string Key, string Value)[] settings) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Development");
            host.UseSetting(
                "ConnectionStrings:Default",
                new NpgsqlConnectionStringBuilder(_server) { Database = _database }.ConnectionString);
            host.UseSetting("Database:SeedDemoData", "false");
            host.UseSetting("Database:FirstAdminUsername", AdminUsername);
            host.UseSetting("Database:FirstAdminPassword", Password);
            host.UseSetting("RateLimit:GuessesPerMinute", "100000");
            foreach (var (key, value) in settings)
            {
                host.UseSetting(key, value);
            }

            host.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(new MovedClock(clock, TimeZoneInfo.Utc)));
        });

    private async Task<string> StartContainerAsync()
    {
        _container = new PostgreSqlBuilder("postgres:17-alpine").Build();
        await _container.StartAsync();
        return _container.GetConnectionString();
    }

    private async Task RunOnServerAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_server);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}

internal sealed class MovedClock(TimeSpan moved, TimeZoneInfo zone) : ZonedClock(zone)
{
    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + moved;
}
