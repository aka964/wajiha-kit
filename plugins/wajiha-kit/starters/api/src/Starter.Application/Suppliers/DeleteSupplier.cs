using Starter.Application.Common;

namespace Starter.Application.Suppliers;

public sealed class DeleteSupplier(ISupplierRepository suppliers, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(Guid id, uint? expectedVersion, CancellationToken cancellationToken)
    {
        suppliers.Remove(await suppliers.LoadAsync(id, expectedVersion, cancellationToken));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
