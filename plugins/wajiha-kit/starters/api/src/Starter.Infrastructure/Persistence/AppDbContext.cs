using Microsoft.EntityFrameworkCore;
using Npgsql;
using Starter.Application.Common;
using Starter.Domain;
using Starter.Domain.Changes;
using Starter.Domain.Notifications;
using Starter.Domain.Suppliers;
using Starter.Domain.Users;

namespace Starter.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options, ICaller caller, TimeProvider clock)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Supplier> Suppliers => Set<Supplier>();

    public DbSet<User> Users => Set<User>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Change> Changes => Set<Change>();

    public DbSet<Notification> Notifications => Set<Notification>();

    /// <summary>Every save writes its own log, in the same transaction.</summary>
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        Changes.AddRange(ChangeLog.Of(ChangeTracker, caller.UserId, clock.GetUtcNow()));
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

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
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: UserConfiguration.UniqueUsernameIndex,
        })
        {
            throw new DomainException(ErrorKind.Conflict, ErrorCodes.UsernameTaken, "username");
        }
    }

    async Task<T> IUnitOfWork.InTransactionAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken)
    {
        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        var result = await work();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
