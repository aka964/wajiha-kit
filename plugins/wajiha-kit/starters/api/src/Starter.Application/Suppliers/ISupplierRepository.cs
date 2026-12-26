using Starter.Domain.Suppliers;

namespace Starter.Application.Suppliers;

public interface ISupplierRepository
{
    void Add(Supplier supplier);

    void Remove(Supplier supplier);

    /// <param name="expectedVersion">
    /// The version the caller read, or null when it did not say. Saving fails when the record has moved on since.
    /// </param>
    /// <exception cref="Domain.DomainException">No supplier has this id, or its version is not the expected one.</exception>
    Task<Supplier> LoadAsync(Guid id, uint? expectedVersion, CancellationToken cancellationToken);
}
