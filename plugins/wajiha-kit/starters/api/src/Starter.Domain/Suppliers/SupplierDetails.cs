namespace Starter.Domain.Suppliers;

/// <summary>What a person types about a supplier. Text is trimmed, and empty optional text means "not given".</summary>
public sealed record SupplierDetails
{
    public const int CodeMaxLength = 30;
    public const int NameMaxLength = 255;
    public const int ContactNameMaxLength = 150;
    public const int PhoneMaxLength = 50;
    public const int EmailMaxLength = 150;
    public const int AddressMaxLength = 500;
    public const int TaxNumberMaxLength = 50;
    public const int NotesMaxLength = 2000;

    public SupplierDetails(
        string code,
        string name,
        string? contactName = null,
        string? phone = null,
        string? email = null,
        string? address = null,
        string? taxNumber = null,
        string? notes = null)
    {
        Code = Required(code, CodeMaxLength, "code");
        Name = Required(name, NameMaxLength, "name");
        ContactName = Optional(contactName, ContactNameMaxLength, "contactName");
        Phone = Optional(phone, PhoneMaxLength, "phone");
        Email = Optional(email, EmailMaxLength, "email");
        Address = Optional(address, AddressMaxLength, "address");
        TaxNumber = Optional(taxNumber, TaxNumberMaxLength, "taxNumber");
        Notes = Optional(notes, NotesMaxLength, "notes");
    }

    public string Code { get; }

    public string Name { get; }

    public string? ContactName { get; }

    public string? Phone { get; }

    public string? Email { get; }

    public string? Address { get; }

    public string? TaxNumber { get; }

    public string? Notes { get; }

    private static string Required(string? value, int maxLength, string field) =>
        Optional(value, maxLength, field)
        ?? throw new DomainException(ErrorKind.Invalid, ErrorCodes.ValidationFailed, field);

    private static string? Optional(string? value, int maxLength, string field)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        return text.Length <= maxLength
            ? text
            : throw new DomainException(ErrorKind.Invalid, ErrorCodes.ValidationFailed, field);
    }
}
