using Microsoft.EntityFrameworkCore;
using Starter.Application.Suppliers;
using Starter.Domain;
using Starter.Domain.Suppliers;

namespace Starter.Infrastructure.Persistence;

internal sealed class SupplierRepository(AppDbContext db) : ISupplierRepository
{
    public void Add(Supplier supplier) => db.Suppliers.Add(supplier);

    public void Remove(Supplier supplier) => db.Suppliers.Remove(supplier);

    public async Task<Supplier> LoadAsync(Guid id, uint? expectedVersion, CancellationToken cancellationToken)
    {
        var supplier = await db.Suppliers.FirstOrDefaultAsync(row => row.Id == id, cancellationToken)
            ?? throw new DomainException(ErrorKind.NotFound, ErrorCodes.SupplierNotFound);

        // A change between this read and the save is caught by the row version when saving.
        return expectedVersion is null || expectedVersion == supplier.Version
            ? supplier
            : throw new DomainException(ErrorKind.Stale, ErrorCodes.StaleVersion);
    }
}
