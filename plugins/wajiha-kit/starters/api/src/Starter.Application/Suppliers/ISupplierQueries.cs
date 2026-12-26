using Starter.Application.Common;

namespace Starter.Application.Suppliers;

/// <summary>What a screen shows about a supplier. Read straight from the store, never through the entity.</summary>
public sealed record SupplierView(
    Guid Id,
    string Code,
    string Name,
    string? ContactName,
    string? Phone,
    string? Email,
    string? Address,
    string? TaxNumber,
    string? Notes,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    uint Version);

public enum SupplierSort
{
    Code,
    Name,
    CreatedAt,
    UpdatedAt,
}

/// <param name="Search">Matches code, name, contact name, phone or email, ignoring case.</param>
public sealed record SupplierFilter(string? Search, bool? IsActive, SupplierSort Sort, bool Descending);

public interface ISupplierQueries
{
    Task<PageResult<SupplierView>> ListAsync(SupplierFilter filter, PageRequest page, CancellationToken cancellationToken);

    /// <exception cref="Domain.DomainException">No supplier has this id.</exception>
    Task<SupplierView> GetAsync(Guid id, CancellationToken cancellationToken);
}
