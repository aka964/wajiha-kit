namespace Starter.Domain.Suppliers;

/// <summary>The reference entity: copy its shape for a new one, then delete it.</summary>
public sealed class Supplier : IRecord
{
    private Supplier()
    {
    }

    public Guid Id { get; private set; }

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    string IRecord.RecordName => Name;

    public string? ContactName { get; private set; }

    public string? Phone { get; private set; }

    public string? Email { get; private set; }

    public string? Address { get; private set; }

    public string? TaxNumber { get; private set; }

    public string? Notes { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Changes on every save (the database sets it). Two people editing one record are told apart by it.</summary>
    public uint Version { get; private set; }

    public static Supplier Register(SupplierDetails details, DateTimeOffset now)
    {
        var supplier = new Supplier { Id = Guid.CreateVersion7(now), IsActive = true, CreatedAt = now };
        supplier.Correct(details, now);
        return supplier;
    }

    /// <summary>Replaces what was typed about the supplier.</summary>
    public void Correct(SupplierDetails details, DateTimeOffset now)
    {
        Code = details.Code;
        Name = details.Name;
        ContactName = details.ContactName;
        Phone = details.Phone;
        Email = details.Email;
        Address = details.Address;
        TaxNumber = details.TaxNumber;
        Notes = details.Notes;
        UpdatedAt = now;
    }

    public void Activate(DateTimeOffset now) => SetActive(true, now);

    public void Deactivate(DateTimeOffset now) => SetActive(false, now);

    private void SetActive(bool isActive, DateTimeOffset now)
    {
        if (IsActive == isActive)
        {
            return;
        }

        IsActive = isActive;
        UpdatedAt = now;
    }
}
