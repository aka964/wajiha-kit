using Starter.Application.Common;
using Starter.Domain.Suppliers;

namespace Starter.Application.Suppliers;

public sealed class CreateSupplier(ISupplierRepository suppliers, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<Guid> HandleAsync(SupplierDetails details, bool isActive, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var supplier = Supplier.Register(details, now);
        if (!isActive)
        {
            supplier.Deactivate(now);
        }

        suppliers.Add(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return supplier.Id;
    }
}
