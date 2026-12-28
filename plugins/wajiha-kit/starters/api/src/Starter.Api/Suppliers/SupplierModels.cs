using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Starter.Api.Http;
using Starter.Application.Suppliers;
using Starter.Domain;
using Starter.Domain.Suppliers;

namespace Starter.Api.Suppliers;

// The lengths come from the domain, so the form, the API and the table agree.
public sealed record SupplierRequest
{
    /// <summary>Unique, ignoring case.</summary>
    /// <example>SUP-001</example>
    [Required, StringLength(SupplierDetails.CodeMaxLength), RegularExpression(TypedText.OneLine)]
    public string Code { get; init; } = "";

    /// <example>Northwind Paper</example>
    [Required, StringLength(SupplierDetails.NameMaxLength), RegularExpression(TypedText.OneLine)]
    public string Name { get; init; } = "";

    /// <example>Sara Ahmed</example>
    [StringLength(SupplierDetails.ContactNameMaxLength), RegularExpression(TypedText.OneLine)]
    public string? ContactName { get; init; }

    /// <example>+964 700 000 0000</example>
    [StringLength(SupplierDetails.PhoneMaxLength), RegularExpression(TypedText.OneLine)]
    public string? Phone { get; init; }

    /// <example>orders@example.com</example>
    [EmailAddress, StringLength(SupplierDetails.EmailMaxLength), RegularExpression(TypedText.OneLine)]
    public string? Email { get; init; }

    /// <example>12 River Street</example>
    [StringLength(SupplierDetails.AddressMaxLength), RegularExpression(TypedText.OneLine)]
    public string? Address { get; init; }

    /// <example>TX-1001</example>
    [StringLength(SupplierDetails.TaxNumberMaxLength), RegularExpression(TypedText.OneLine)]
    public string? TaxNumber { get; init; }

    /// <example>Delivers on Sundays</example>
    [StringLength(SupplierDetails.NotesMaxLength), RegularExpression(TypedText.Lines)]
    public string? Notes { get; init; }

    [DefaultValue(true)]
    public bool IsActive { get; init; } = true;

    public SupplierDetails ToDetails() => new(Code, Name, ContactName, Phone, Email, Address, TaxNumber, Notes);
}

public sealed record SupplierResponse
{
    [ReadOnly(true)]
    public required Guid Id { get; init; }

    /// <summary>Unique, ignoring case.</summary>
    /// <example>SUP-001</example>
    public required string Code { get; init; }

    /// <example>Northwind Paper</example>
    public required string Name { get; init; }

    /// <example>Sara Ahmed</example>
    public required string? ContactName { get; init; }

    /// <example>+964 700 000 0000</example>
    public required string? Phone { get; init; }

    /// <example>orders@example.com</example>
    public required string? Email { get; init; }

    /// <example>12 River Street</example>
    public required string? Address { get; init; }

    /// <example>TX-1001</example>
    public required string? TaxNumber { get; init; }

    /// <example>Delivers on Sundays</example>
    public required string? Notes { get; init; }

    /// <summary>False hides the supplier from new work.</summary>
    /// <example>true</example>
    public required bool IsActive { get; init; }

    /// <example>2030-01-15T09:30:00+00:00</example>
    [ReadOnly(true)]
    public required DateTimeOffset CreatedAt { get; init; }

    /// <example>2030-01-15T09:30:00+00:00</example>
    [ReadOnly(true)]
    public required DateTimeOffset UpdatedAt { get; init; }

    public static SupplierResponse From(SupplierView view) => new()
    {
        Id = view.Id,
        Code = view.Code,
        Name = view.Name,
        ContactName = view.ContactName,
        Phone = view.Phone,
        Email = view.Email,
        Address = view.Address,
        TaxNumber = view.TaxNumber,
        Notes = view.Notes,
        IsActive = view.IsActive,
        CreatedAt = view.CreatedAt,
        UpdatedAt = view.UpdatedAt,
    };
}

public sealed record SupplierListQuery : PageQuery
{
    [Description("The order, as `field,direction`.")]
    [FromQuery(Name = "sort"), DefaultValue("name,asc")]
    [RegularExpression("^(code|name|createdAt|updatedAt),(asc|desc)$")]
    public string Sort { get; init; } = "name,asc";

    [Description("Part of the code, name, contact name, phone or email, ignoring case.")]
    [FromQuery(Name = "q"), StringLength(100), RegularExpression(TypedText.OneLine)]
    public string? Search { get; init; }

    [Description("Only active, or only inactive, suppliers.")]
    [FromQuery(Name = "isActive")]
    public bool? IsActive { get; init; }

    public SupplierFilter ToFilter()
    {
        var (field, descending) = ReadSort<SupplierSort>(Sort);
        return new SupplierFilter(Search, IsActive, field, descending);
    }
}
