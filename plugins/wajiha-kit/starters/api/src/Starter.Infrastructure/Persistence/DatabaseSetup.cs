using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Starter.Application.Auth;
using Starter.Domain.Suppliers;
using Starter.Domain.Users;

namespace Starter.Infrastructure.Persistence;

/// <summary>The <c>Database</c> section: what happens to the database when the API starts.</summary>
public sealed class DatabaseOptions
{
    public const string Section = "Database";

    /// <summary>Applies the migrations. For development; a real deployment runs the <c>migrate</c> command first.</summary>
    public bool MigrateOnStart { get; init; }

    /// <summary>Adds invented suppliers and a read-only user to an empty database. Never on a real one.</summary>
    public bool SeedDemoData { get; init; }

    /// <summary>The first administrator. Created only while there is no user at all, so it is safe to leave set.</summary>
    public string? FirstAdminUsername { get; init; }

    public string? FirstAdminPassword { get; init; }
}

public static class DatabaseSetup
{
    /// <param name="services">The application's services.</param>
    /// <param name="migrate">Applies the migrations whatever <see cref="DatabaseOptions.MigrateOnStart"/> says: the <c>migrate</c> command.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    public static async Task PrepareDatabaseAsync(this IServiceProvider services, bool migrate, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<IConfiguration>()
            .GetSection(DatabaseOptions.Section).Get<DatabaseOptions>() ?? new DatabaseOptions();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwords = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();

        if (migrate || options.MigrateOnStart)
        {
            await db.Database.MigrateAsync(cancellationToken);
        }

        if (options is { FirstAdminUsername.Length: > 0, FirstAdminPassword: { } password }
            && !await db.Users.AnyAsync(cancellationToken))
        {
            if (password.Length < User.PasswordMinLength)
            {
                throw new InvalidOperationException(
                    $"Database:FirstAdminPassword needs at least {User.PasswordMinLength} characters.");
            }

            var hash = passwords.Hash(password);
            db.Users.Add(User.Register(options.FirstAdminUsername, options.FirstAdminUsername, Roles.Admin, hash, now));
            if (options.SeedDemoData)
            {
                db.Users.Add(User.Register("viewer", "Viewer", Roles.Viewer, hash, now));
            }
        }

        if (options.SeedDemoData && !await db.Suppliers.AnyAsync(cancellationToken))
        {
            db.Suppliers.AddRange(DemoSuppliers(now));
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static IEnumerable<Supplier> DemoSuppliers(DateTimeOffset now)
    {
        string[] names =
        [
            "Northwind Paper", "مكتبة الأفق", "Blue Harbor Trading", "شركة النخيل للتجهيزات", "Cedar Office Supplies",
            "مؤسسة الضفاف", "Granite Tools", "معمل السنابل", "Lakeside Packaging", "الركن للأثاث المكتبي", "Maple Print House",
            "شركة المدار التقنية",
        ];
        return names.Select((name, index) =>
        {
            var supplier = Supplier.Register(
                new SupplierDetails($"SUP-{index + 1:000}", name, email: $"supplier{index + 1}@example.com"),
                now.AddMinutes(index - names.Length));
            if (index % 5 == 4)
            {
                supplier.Deactivate(now);
            }

            return supplier;
        });
    }
}
