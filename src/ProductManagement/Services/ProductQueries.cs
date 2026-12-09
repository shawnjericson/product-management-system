using Microsoft.EntityFrameworkCore;
using ProductManagement.Data;
using ProductManagement.Models;

namespace ProductManagement.Services;

/// <summary>Một dòng sản phẩm kèm tên danh mục và nhà cung cấp.</summary>
public sealed record ProductView(
    int Id, string Name, decimal Price, int Quantity, string CategoryName, string SupplierName);

/// <summary>Thống kê theo danh mục.</summary>
/// <param name="ProductCount">Số mặt hàng (số sản phẩm) trong danh mục.</param>
/// <param name="TotalQuantity">Tổng số lượng tồn kho của các sản phẩm trong danh mục.</param>
/// <param name="InventoryValue">Tổng giá trị tồn kho (Price × Quantity) của danh mục.</param>
public sealed record CategoryStatistic(
    int CategoryId, string CategoryName, int ProductCount, int TotalQuantity, decimal InventoryValue);

/// <summary>
/// Truy vấn LINQ (Bài 3). Mọi truy vấn được EF Core dịch sang SQL và chạy trên database;
/// kết quả trả về là projection (chỉ lấy đúng cột cần), không tracking.
/// </summary>
public sealed class ProductQueries(IDbContextFactory<AppDbContext> dbFactory)
{
    private const char LikeEscape = '\\';

    /// <summary>Tìm sản phẩm có tên chứa từ khóa (không phân biệt hoa thường).</summary>
    public async Task<IReadOnlyList<ProductView>> SearchByNameAsync(
        string keyword, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            throw new ArgumentException("Từ khóa không được để trống.", nameof(keyword));
        }

        // Escape %, _ và [ để từ khóa được so khớp đúng nghĩa đen
        string pattern = $"%{EscapeLike(keyword.Trim())}%";

        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Products
            .AsNoTracking()
            .Where(product => EF.Functions.Like(product.Name, pattern, LikeEscape.ToString()))
            .OrderBy(product => product.Name)
            .Select(ToView)
            .ToListAsync(cancellationToken);
    }

    /// <summary>Lọc sản phẩm có giá trong khoảng [min, max], sắp xếp theo giá tăng dần.</summary>
    public async Task<IReadOnlyList<ProductView>> FilterByPriceAsync(
        decimal min, decimal max, CancellationToken cancellationToken = default)
    {
        if (min < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(min), min, "Giá tối thiểu không được âm.");
        }

        if (min > max)
        {
            throw new ArgumentException("Giá tối thiểu phải nhỏ hơn hoặc bằng giá tối đa.", nameof(min));
        }

        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Products
            .AsNoTracking()
            .Where(product => product.Price >= min && product.Price <= max)
            .OrderBy(product => product.Price)
            .ThenBy(product => product.Id)
            .Select(ToView)
            .ToListAsync(cancellationToken);
    }

    /// <summary>Danh sách sản phẩm kèm tên danh mục và nhà cung cấp, viết bằng query syntax với join.</summary>
    public async Task<IReadOnlyList<ProductView>> GetWithCategoryAndSupplierAsync(
        CancellationToken cancellationToken = default)
    {
        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);

        var query =
            from product in db.Products
            join category in db.Categories on product.CategoryId equals category.Id
            join supplier in db.Suppliers on product.SupplierId equals supplier.Id
            orderby product.Id
            select new ProductView(
                product.Id, product.Name, product.Price, product.Quantity, category.Name, supplier.Name);

        return await query.AsNoTracking().ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Thống kê theo danh mục: số mặt hàng, tổng số lượng tồn và giá trị tồn.
    /// Danh mục chưa có sản phẩm vẫn xuất hiện với giá trị 0.
    /// </summary>
    public async Task<IReadOnlyList<CategoryStatistic>> GetCategoryStatisticsAsync(
        CancellationToken cancellationToken = default)
    {
        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Categories
            .AsNoTracking()
            .OrderBy(category => category.Id)
            .Select(category => new CategoryStatistic(
                category.Id,
                category.Name,
                category.Products.Count,
                category.Products.Sum(product => product.Quantity),
                category.Products.Sum(product => product.Price * product.Quantity)))
            .ToListAsync(cancellationToken);
    }

    /// <summary>Tổng giá trị hàng tồn kho = Σ (Price × Quantity).</summary>
    public async Task<decimal> GetInventoryValueAsync(CancellationToken cancellationToken = default)
    {
        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Products.SumAsync(product => product.Price * product.Quantity, cancellationToken);
    }

    private static readonly System.Linq.Expressions.Expression<Func<Product, ProductView>> ToView =
        product => new ProductView(
            product.Id, product.Name, product.Price, product.Quantity, product.Category.Name, product.Supplier.Name);

    internal static string EscapeLike(string value) =>
        value.Replace(@"\", @"\\", StringComparison.Ordinal)
             .Replace("%", @"\%", StringComparison.Ordinal)
             .Replace("_", @"\_", StringComparison.Ordinal)
             .Replace("[", @"\[", StringComparison.Ordinal);
}
