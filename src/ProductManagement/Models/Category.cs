namespace ProductManagement.Models;

/// <summary>Danh mục sản phẩm. Một danh mục có nhiều sản phẩm (One-to-Many).</summary>
public sealed class Category
{
    public const int NameMaxLength = 100;

    public int Id { get; set; }

    /// <summary>Tên danh mục: bắt buộc, không trùng.</summary>
    public required string Name { get; set; }

    /// <summary>Navigation: các sản phẩm thuộc danh mục.</summary>
    public ICollection<Product> Products { get; } = new List<Product>();
}
