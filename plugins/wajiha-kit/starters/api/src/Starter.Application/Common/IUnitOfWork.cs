namespace Starter.Application.Common;

/// <summary>Saves everything the use case changed, in one transaction.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Runs the work in one transaction, so a lock taken while loading holds until everything is saved. An exception
    /// inside it changes nothing: what must stay after a refusal is returned, and refused afterwards.
    /// </summary>
    Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken);
}
