namespace ProductManagement.Models;

/// <summary>Sản phẩm. Mỗi sản phẩm thuộc một danh mục và do một nhà cung cấp cung cấp.</summary>
public sealed class Product
{
    public const int NameMaxLength = 200;

    public int Id { get; set; }

    /// <summary>Tên sản phẩm: bắt buộc.</summary>
    public required string Name { get; set; }

    /// <summary>Đơn giá (VND), lưu dạng <c>decimal(18,2)</c>; phải lớn hơn 0.</summary>
    public decimal Price { get; set; }

    /// <summary>Số lượng tồn kho; không được âm.</summary>
    public int Quantity { get; set; }

    /// <summary>Khóa ngoại đến <see cref="Category.Id"/>.</summary>
    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    /// <summary>Khóa ngoại đến <see cref="Supplier.Id"/>.</summary>
    public int SupplierId { get; set; }

    public Supplier Supplier { get; set; } = null!;
}
