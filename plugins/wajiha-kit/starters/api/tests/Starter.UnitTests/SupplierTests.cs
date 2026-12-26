using Starter.Domain;
using Starter.Domain.Suppliers;

namespace Starter.UnitTests;

public class SupplierTests
{
    private static readonly DateTimeOffset Start = new(2030, 1, 15, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Details_TrimText_AndTreatEmptyOptionalTextAsNotGiven()
    {
        var details = new SupplierDetails("  SUP-1 ", " Paper ", contactName: "   ", phone: " 123 ");

        Assert.Equal(("SUP-1", "Paper", null, "123"), (details.Code, details.Name, details.ContactName, details.Phone));
    }

    [Theory]
    [InlineData("", "Paper", "code")]
    [InlineData("   ", "Paper", "code")]
    [InlineData("SUP-1", "", "name")]
    [InlineData("0123456789012345678901234567890", "Paper", "code")]
    public void Details_RefuseWhatIsNotValid(string code, string name, string blamed)
    {
        var refusal = Assert.Throws<DomainException>(() => new SupplierDetails(code, name));

        Assert.Equal((ErrorKind.Invalid, blamed), (refusal.Kind, refusal.Field));
    }

    [Fact]
    public void Register_StartsActive()
    {
        var supplier = Supplier.Register(new SupplierDetails("SUP-1", "Paper"), Start);

        Assert.True(supplier.IsActive);
        Assert.Equal((Start, Start), (supplier.CreatedAt, supplier.UpdatedAt));
    }

    [Fact]
    public void Deactivate_ChangesTheTimeOnce()
    {
        var supplier = Supplier.Register(new SupplierDetails("SUP-1", "Paper"), Start);

        supplier.Deactivate(Start.AddHours(1));
        supplier.Deactivate(Start.AddHours(2));

        Assert.False(supplier.IsActive);
        Assert.Equal(Start.AddHours(1), supplier.UpdatedAt);
    }
}
