namespace ProductManagement.Models;

/// <summary>Nhà cung cấp. Một nhà cung cấp cung cấp nhiều sản phẩm (One-to-Many).</summary>
public sealed class Supplier
{
    public const int NameMaxLength = 150;
    public const int PhoneMaxLength = 20;

    public int Id { get; set; }

    /// <summary>Tên nhà cung cấp: bắt buộc, không trùng.</summary>
    public required string Name { get; set; }

    /// <summary>Số điện thoại liên hệ: bắt buộc.</summary>
    public required string Phone { get; set; }

    /// <summary>Navigation: các sản phẩm do nhà cung cấp này cung cấp.</summary>
    public ICollection<Product> Products { get; } = new List<Product>();
}
