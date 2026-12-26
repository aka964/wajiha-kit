namespace Starter.Application.Common;

/// <summary>Saves everything the use case changed, in one transaction.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
