using ProductManagement.Models;
using ProductManagement.Services;

namespace ProductManagement.Tests;

public sealed class ProductServiceTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private async Task<(int CategoryId, int SupplierId)> CreateReferencesAsync()
    {
        Category category = await _db.Categories.CreateAsync("Laptop");
        Supplier supplier = await _db.Suppliers.CreateAsync("Sao Việt Distribution", "0901000001");
        return (category.Id, supplier.Id);
    }

    [Fact]
    public async Task Create_ValidProduct_IsSavedWithRelations()
    {
        (int categoryId, int supplierId) = await CreateReferencesAsync();

        Product created = await _db.Products.CreateAsync(
            new ProductInput("Laptop Dell Inspiron 15", 15_990_000m, 12, categoryId, supplierId));

        Product? stored = await _db.Products.FindAsync(created.Id);
        Assert.NotNull(stored);
        Assert.Equal("Laptop Dell Inspiron 15", stored.Name);
        Assert.Equal(15_990_000m, stored.Price);
        Assert.Equal(12, stored.Quantity);
        Assert.Equal("Laptop", stored.Category.Name);
        Assert.Equal("Sao Việt Distribution", stored.Supplier.Name);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-100, 1)]
    [InlineData(1_000, -1)]
    public async Task Create_InvalidPriceOrQuantity_Throws(int price, int quantity)
    {
        (int categoryId, int supplierId) = await CreateReferencesAsync();

        await Assert.ThrowsAsync<ArgumentException>(
            () => _db.Products.CreateAsync(new ProductInput("Sai", price, quantity, categoryId, supplierId)));
        Assert.Empty(await _db.Products.GetAllAsync());
    }

    [Fact]
    public async Task Create_ZeroQuantity_IsAllowed()
    {
        (int categoryId, int supplierId) = await CreateReferencesAsync();

        Product created = await _db.Products.CreateAsync(new ProductInput("Hết hàng", 1_000m, 0, categoryId, supplierId));

        Assert.Equal(0, (await _db.Products.FindAsync(created.Id))?.Quantity);
    }

    [Fact]
    public async Task Create_UnknownCategory_Throws()
    {
        (_, int supplierId) = await CreateReferencesAsync();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _db.Products.CreateAsync(new ProductInput("Sai", 1_000m, 1, CategoryId: 999, supplierId)));
    }

    [Fact]
    public async Task Create_UnknownSupplier_Throws()
    {
        (int categoryId, _) = await CreateReferencesAsync();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _db.Products.CreateAsync(new ProductInput("Sai", 1_000m, 1, categoryId, SupplierId: 999)));
    }

    [Fact]
    public async Task Update_ChangesAllFields()
    {
        (int categoryId, int supplierId) = await CreateReferencesAsync();
        Category phone = await _db.Categories.CreateAsync("Điện thoại");
        Supplier other = await _db.Suppliers.CreateAsync("Nam Á Supply", "0903000003");
        Product product = await _db.Products.CreateAsync(new ProductInput("Cũ", 1_000m, 1, categoryId, supplierId));

        await _db.Products.UpdateAsync(product.Id, new ProductInput("Mới", 2_500m, 9, phone.Id, other.Id));

        Product? stored = await _db.Products.FindAsync(product.Id);
        Assert.NotNull(stored);
        Assert.Equal(("Mới", 2_500m, 9, "Điện thoại", "Nam Á Supply"),
            (stored.Name, stored.Price, stored.Quantity, stored.Category.Name, stored.Supplier.Name));
    }

    [Fact]
    public async Task Update_UnknownProduct_Throws()
    {
        (int categoryId, int supplierId) = await CreateReferencesAsync();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _db.Products.UpdateAsync(999, new ProductInput("X", 1_000m, 1, categoryId, supplierId)));
    }

    [Fact]
    public async Task Delete_RemovesProduct()
    {
        (int categoryId, int supplierId) = await CreateReferencesAsync();
        Product product = await _db.Products.CreateAsync(new ProductInput("Tạm", 1_000m, 1, categoryId, supplierId));

        await _db.Products.DeleteAsync(product.Id);

        Assert.Null(await _db.Products.FindAsync(product.Id));
    }

    [Fact]
    public async Task Delete_UnknownProduct_Throws() =>
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _db.Products.DeleteAsync(999));
}
