using Starter.Application.Common;
using Starter.Domain.Suppliers;

namespace Starter.Application.Suppliers;

public sealed class UpdateSupplier(ISupplierRepository suppliers, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task HandleAsync(
        Guid id, SupplierDetails details, bool isActive, uint? expectedVersion, CancellationToken cancellationToken)
    {
        var supplier = await suppliers.LoadAsync(id, expectedVersion, cancellationToken);
        var now = clock.GetUtcNow();
        supplier.Correct(details, now);
        if (isActive)
        {
            supplier.Activate(now);
        }
        else
        {
            supplier.Deactivate(now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
