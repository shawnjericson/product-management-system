using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductManagement.Models;

namespace ProductManagement.Data.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // Ràng buộc nghiệp vụ được giữ ở cả database: giá > 0, số lượng không âm
        builder.ToTable("Products", table =>
        {
            table.HasCheckConstraint("CK_Products_Price_Positive", "[Price] > 0");
            table.HasCheckConstraint("CK_Products_Quantity_NonNegative", "[Quantity] >= 0");
        });

        builder.HasKey(product => product.Id);

        builder.Property(product => product.Name)
               .IsRequired()
               .HasMaxLength(Product.NameMaxLength);

        builder.Property(product => product.Price)
               .HasPrecision(18, 2);

        // Hỗ trợ truy vấn lọc theo khoảng giá
        builder.HasIndex(product => product.Price);

        // Category 1 - n Product. Restrict: không cho xóa danh mục khi còn sản phẩm
        builder.HasOne(product => product.Category)
               .WithMany(category => category.Products)
               .HasForeignKey(product => product.CategoryId)
               .IsRequired()
               .OnDelete(DeleteBehavior.Restrict);

        // Supplier 1 - n Product. Restrict: không cho xóa nhà cung cấp khi còn sản phẩm
        builder.HasOne(product => product.Supplier)
               .WithMany(supplier => supplier.Products)
               .HasForeignKey(product => product.SupplierId)
               .IsRequired()
               .OnDelete(DeleteBehavior.Restrict);
    }
}
