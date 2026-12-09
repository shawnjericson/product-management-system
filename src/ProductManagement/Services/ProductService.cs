using Microsoft.EntityFrameworkCore;
using ProductManagement.Data;
using ProductManagement.Models;

namespace ProductManagement.Services;

/// <summary>Dữ liệu nhập khi thêm hoặc sửa sản phẩm.</summary>
public sealed record ProductInput(string Name, decimal Price, int Quantity, int CategoryId, int SupplierId);

/// <summary>
/// Thêm, xem, sửa, xóa sản phẩm (Bài 2). Mỗi thao tác dùng một DbContext ngắn hạn,
/// nên lệnh đọc luôn truy vấn thật vào database.
/// </summary>
public sealed class ProductService(IDbContextFactory<AppDbContext> dbFactory)
{
    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Products
            .AsNoTracking()
            .OrderBy(product => product.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Product?> FindAsync(int id, CancellationToken cancellationToken = default)
    {
        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .Include(product => product.Supplier)
            .SingleOrDefaultAsync(product => product.Id == id, cancellationToken);
    }

    public async Task<Product?> FindByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        Rules.Ensure(Rules.CheckName(name, Product.NameMaxLength), nameof(name));
        string normalized = name.Trim();

        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Products
            .AsNoTracking()
            .OrderBy(product => product.Id)
            .FirstOrDefaultAsync(product => product.Name == normalized, cancellationToken);
    }

    public async Task<Product> CreateAsync(ProductInput input, CancellationToken cancellationToken = default)
    {
        Validate(input);

        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await EnsureReferencesExistAsync(db, input, cancellationToken);

        var product = new Product
        {
            Name = input.Name.Trim(),
            Price = input.Price,
            Quantity = input.Quantity,
            CategoryId = input.CategoryId,
            SupplierId = input.SupplierId,
        };

        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);
        return product;
    }

    public async Task<Product> UpdateAsync(int id, ProductInput input, CancellationToken cancellationToken = default)
    {
        Validate(input);

        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        Product product = await db.Products.FindAsync([id], cancellationToken) ?? throw NotFound(id);
        await EnsureReferencesExistAsync(db, input, cancellationToken);

        product.Name = input.Name.Trim();
        product.Price = input.Price;
        product.Quantity = input.Quantity;
        product.CategoryId = input.CategoryId;
        product.SupplierId = input.SupplierId;

        await db.SaveChangesAsync(cancellationToken);
        return product;
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        Product product = await db.Products.FindAsync([id], cancellationToken) ?? throw NotFound(id);

        db.Products.Remove(product);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static void Validate(ProductInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Rules.Ensure(Rules.CheckName(input.Name, Product.NameMaxLength), nameof(input));
        Rules.Ensure(Rules.CheckPrice(input.Price), nameof(input));
        Rules.Ensure(Rules.CheckQuantity(input.Quantity), nameof(input));
    }

    // Ràng buộc: danh mục và nhà cung cấp phải tồn tại
    private static async Task EnsureReferencesExistAsync(
        AppDbContext db, ProductInput input, CancellationToken cancellationToken)
    {
        if (!await db.Categories.AnyAsync(category => category.Id == input.CategoryId, cancellationToken))
        {
            throw new KeyNotFoundException($"Danh mục Id = {input.CategoryId} không tồn tại.");
        }

        if (!await db.Suppliers.AnyAsync(supplier => supplier.Id == input.SupplierId, cancellationToken))
        {
            throw new KeyNotFoundException($"Nhà cung cấp Id = {input.SupplierId} không tồn tại.");
        }
    }

    private static KeyNotFoundException NotFound(int id) => new($"Không tìm thấy sản phẩm Id = {id}.");
}
