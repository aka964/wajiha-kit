using Microsoft.EntityFrameworkCore;
using Npgsql;
using Starter.Application.Common;
using Starter.Domain;
using Starter.Domain.Suppliers;
using Starter.Domain.Users;

namespace Starter.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Supplier> Suppliers => Set<Supplier>();

    public DbSet<User> Users => Set<User>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    /// <summary>
    /// The database has the last word on uniqueness and on who saved first. Its refusals become expected errors here,
    /// so no use case checks first and saves later.
    /// </summary>
    async Task IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DomainException(ErrorKind.Stale, ErrorCodes.StaleVersion);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: SupplierConfiguration.UniqueCodeIndex,
        })
        {
            throw new DomainException(ErrorKind.Conflict, ErrorCodes.SupplierCodeTaken, "code");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
