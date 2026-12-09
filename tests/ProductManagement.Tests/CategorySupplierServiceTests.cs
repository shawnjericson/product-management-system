using ProductManagement.Models;

namespace ProductManagement.Tests;

public sealed class CategorySupplierServiceTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task CreateCategory_SavesTrimmedName_AndListsIt()
    {
        Category created = await _db.Categories.CreateAsync("  Laptop  ");

        IReadOnlyList<Category> all = await _db.Categories.GetAllAsync();
        Assert.True(created.Id > 0);
        Assert.Equal("Laptop", Assert.Single(all).Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateCategory_BlankName_Throws(string name) =>
        await Assert.ThrowsAsync<ArgumentException>(() => _db.Categories.CreateAsync(name));

    [Fact]
    public async Task CreateCategory_DuplicateName_Throws()
    {
        await _db.Categories.CreateAsync("Laptop");

        await Assert.ThrowsAsync<InvalidOperationException>(() => _db.Categories.CreateAsync("Laptop"));
    }

    [Fact]
    public async Task CreateSupplier_SavesNameAndPhone()
    {
        Supplier created = await _db.Suppliers.CreateAsync("Sao Việt Distribution", " 0901 000 001 ");

        Supplier stored = Assert.Single(await _db.Suppliers.GetAllAsync());
        Assert.Equal(created.Id, stored.Id);
        Assert.Equal("Sao Việt Distribution", stored.Name);
        Assert.Equal("0901 000 001", stored.Phone);
    }

    [Fact]
    public async Task CreateSupplier_InvalidPhone_Throws() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _db.Suppliers.CreateAsync("Nam Á Supply", "abc"));

    [Fact]
    public async Task CreateSupplier_DuplicateName_Throws()
    {
        await _db.Suppliers.CreateAsync("Nam Á Supply", "0903000003");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _db.Suppliers.CreateAsync("Nam Á Supply", "0903000004"));
    }
}
