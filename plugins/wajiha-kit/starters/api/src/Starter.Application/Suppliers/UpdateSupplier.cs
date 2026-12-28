using Starter.Application.Auth;
using Starter.Application.Common;
using Starter.Application.Notifications;
using Starter.Domain.Suppliers;

namespace Starter.Application.Suppliers;

public sealed class UpdateSupplier(
    ISupplierRepository suppliers, INotifier notifier, IUnitOfWork unitOfWork, TimeProvider clock)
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
        else if (supplier.IsActive)
        {
            supplier.Deactivate(now);
            await notifier.NotifyHoldersAsync(
                Permissions.SupplierUpdate, Notices.SupplierStopped(supplier), cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
