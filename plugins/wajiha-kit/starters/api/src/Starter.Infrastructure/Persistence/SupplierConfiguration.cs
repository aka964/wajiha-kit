using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Starter.Domain.Suppliers;

namespace Starter.Infrastructure.Persistence;

internal sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public const string UniqueCodeIndex = "ux_suppliers_code_key";

    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.HasKey(supplier => supplier.Id);
        builder.Property(supplier => supplier.Code).HasMaxLength(SupplierDetails.CodeMaxLength);
        builder.Property(supplier => supplier.Name).HasMaxLength(SupplierDetails.NameMaxLength);
        builder.Property(supplier => supplier.ContactName).HasMaxLength(SupplierDetails.ContactNameMaxLength);
        builder.Property(supplier => supplier.Phone).HasMaxLength(SupplierDetails.PhoneMaxLength);
        builder.Property(supplier => supplier.Email).HasMaxLength(SupplierDetails.EmailMaxLength);
        builder.Property(supplier => supplier.Address).HasMaxLength(SupplierDetails.AddressMaxLength);
        builder.Property(supplier => supplier.TaxNumber).HasMaxLength(SupplierDetails.TaxNumberMaxLength);
        builder.Property(supplier => supplier.Notes).HasMaxLength(SupplierDetails.NotesMaxLength);
        builder.Property(supplier => supplier.Version).IsRowVersion();

        // "SUP-1" and "sup-1" are one code.
        builder.Property<string>("CodeKey").HasComputedColumnSql("lower(code)", stored: true);
        builder.HasIndex("CodeKey").IsUnique().HasDatabaseName(UniqueCodeIndex);

        // One index per column the list sorts on, with the id that breaks ties. Search (?q=) reads the table: add a
        // pg_trgm index when it grows past some tens of thousands of rows.
        builder.HasIndex(supplier => new { supplier.Name, supplier.Id });
        builder.HasIndex(supplier => new { supplier.Code, supplier.Id });
        builder.HasIndex(supplier => new { supplier.CreatedAt, supplier.Id });
        builder.HasIndex(supplier => new { supplier.UpdatedAt, supplier.Id });
    }
}
