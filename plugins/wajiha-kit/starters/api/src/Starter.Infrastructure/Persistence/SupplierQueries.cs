using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Starter.Application.Common;
using Starter.Application.Suppliers;
using Starter.Domain;
using Starter.Domain.Suppliers;

namespace Starter.Infrastructure.Persistence;

internal sealed class SupplierQueries(AppDbContext db) : ISupplierQueries
{
    private static readonly Expression<Func<Supplier, SupplierView>> ToView = supplier => new SupplierView(
        supplier.Id,
        supplier.Code,
        supplier.Name,
        supplier.ContactName,
        supplier.Phone,
        supplier.Email,
        supplier.Address,
        supplier.TaxNumber,
        supplier.Notes,
        supplier.IsActive,
        supplier.CreatedAt,
        supplier.UpdatedAt,
        supplier.Version);

    public Task<PageResult<SupplierView>> ListAsync(
        SupplierFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        var rows = db.Suppliers.AsNoTracking();
        if (filter.IsActive is { } isActive)
        {
            rows = rows.Where(supplier => supplier.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = LikePattern.Contains(filter.Search.Trim());
            rows = rows.Where(supplier =>
                EF.Functions.ILike(supplier.Code, pattern, LikePattern.Escape)
                || EF.Functions.ILike(supplier.Name, pattern, LikePattern.Escape)
                || EF.Functions.ILike(supplier.ContactName!, pattern, LikePattern.Escape)
                || EF.Functions.ILike(supplier.Phone!, pattern, LikePattern.Escape)
                || EF.Functions.ILike(supplier.Email!, pattern, LikePattern.Escape));
        }

        var sorted = filter.Sort switch
        {
            SupplierSort.Code => rows.OrderBy(supplier => supplier.Code, filter.Descending),
            SupplierSort.CreatedAt => rows.OrderBy(supplier => supplier.CreatedAt, filter.Descending),
            SupplierSort.UpdatedAt => rows.OrderBy(supplier => supplier.UpdatedAt, filter.Descending),
            _ => rows.OrderBy(supplier => supplier.Name, filter.Descending),
        };

        // The id makes the order total: without it, rows with equal names could move between two pages.
        return (filter.Descending ? sorted.ThenByDescending(row => row.Id) : sorted.ThenBy(row => row.Id))
            .Select(ToView)
            .ToPageAsync(page, cancellationToken);
    }

    public async Task<SupplierView> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Suppliers.AsNoTracking().Where(row => row.Id == id).Select(ToView).FirstOrDefaultAsync(cancellationToken)
        ?? throw new DomainException(ErrorKind.NotFound, ErrorCodes.SupplierNotFound);
}
