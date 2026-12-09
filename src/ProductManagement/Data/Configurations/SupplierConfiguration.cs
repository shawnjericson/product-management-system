using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductManagement.Models;

namespace ProductManagement.Data.Configurations;

public sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Suppliers");
        builder.HasKey(supplier => supplier.Id);

        builder.Property(supplier => supplier.Name)
               .IsRequired()
               .HasMaxLength(Supplier.NameMaxLength);

        builder.Property(supplier => supplier.Phone)
               .IsRequired()
               .HasMaxLength(Supplier.PhoneMaxLength)
               .IsUnicode(false);

        builder.HasIndex(supplier => supplier.Name).IsUnique();
    }
}
