using ProductManagement.Data;
using ProductManagement.Services;

namespace ProductManagement.Tests;

/// <summary>Kiểm tra các truy vấn Bài 3 trên bộ dữ liệu mẫu (8 sản phẩm, 3 danh mục, 3 nhà cung cấp).</summary>
public sealed class ProductQueriesTests : IAsyncLifetime, IDisposable
{
    private readonly TestDatabase _db = new();

    public async Task InitializeAsync() => await _db.Seeder.SeedAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task SearchByName_IsCaseInsensitive_AndOrderedByName()
    {
        IReadOnlyList<ProductView> result = await _db.Queries.SearchByNameAsync("LAPTOP");

        Assert.Equal(["Laptop ASUS Vivobook 14", "Laptop Dell Inspiron 15"], result.Select(p => p.Name));
    }

    [Fact]
    public async Task SearchByName_TreatsWildcardsLiterally()
    {
        Assert.Empty(await _db.Queries.SearchByNameAsync("%"));
        Assert.Empty(await _db.Queries.SearchByNameAsync("_"));
    }

    [Fact]
    public async Task SearchByName_BlankKeyword_Throws() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _db.Queries.SearchByNameAsync(" "));

    [Fact]
    public async Task FilterByPrice_ReturnsProductsInRange_SortedByPrice()
    {
        IReadOnlyList<ProductView> result = await _db.Queries.FilterByPriceAsync(5_000_000m, 15_000_000m);

        Assert.Equal(
            ["Tai nghe Sony WH-1000XM5", "Samsung Galaxy A55", "Laptop ASUS Vivobook 14"],
            result.Select(p => p.Name));
    }

    [Fact]
    public async Task FilterByPrice_IncludesBoundaries()
    {
        IReadOnlyList<ProductView> result = await _db.Queries.FilterByPriceAsync(390_000m, 1_290_000m);

        Assert.Equal(["Chuột Logitech M331", "Bàn phím cơ Akko 3068"], result.Select(p => p.Name));
    }

    [Fact]
    public async Task FilterByPrice_MinGreaterThanMax_Throws() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _db.Queries.FilterByPriceAsync(10m, 5m));

    [Fact]
    public async Task GetWithCategoryAndSupplier_ReturnsNamesForEveryProduct()
    {
        IReadOnlyList<ProductView> result = await _db.Queries.GetWithCategoryAndSupplierAsync();

        Assert.Equal(SampleData.Products.Count, result.Count);
        Assert.All(SampleData.Products, sample =>
        {
            ProductView view = Assert.Single(result, p => p.Name == sample.Name);
            Assert.Equal(sample.CategoryName, view.CategoryName);
            Assert.Equal(sample.SupplierName, view.SupplierName);
        });
    }

    [Fact]
    public async Task CategoryStatistics_CountsProductsQuantityAndValue()
    {
        await _db.Categories.CreateAsync("Danh mục trống");

        IReadOnlyList<CategoryStatistic> stats = await _db.Queries.GetCategoryStatisticsAsync();

        Assert.Equal(
            [
                (SampleData.Laptop, 3, 25, 439_750_000m),
                (SampleData.Phone, 2, 25, 372_250_000m),
                (SampleData.Accessory, 3, 46, 60_540_000m),
                ("Danh mục trống", 0, 0, 0m),
            ],
            stats.Select(s => (s.CategoryName, s.ProductCount, s.TotalQuantity, s.InventoryValue)));
    }

    [Fact]
    public async Task InventoryValue_IsSumOfPriceTimesQuantity()
    {
        decimal expected = SampleData.Products.Sum(p => p.Price * p.Quantity);

        Assert.Equal(872_540_000m, expected);
        Assert.Equal(expected, await _db.Queries.GetInventoryValueAsync());
    }

    [Fact]
    public async Task InventoryValue_EmptyDatabase_IsZero()
    {
        using var empty = new TestDatabase();

        Assert.Equal(0m, await empty.Queries.GetInventoryValueAsync());
    }

    [Fact]
    public async Task Seed_RunTwice_DoesNotDuplicate()
    {
        SeedSummary second = await _db.Seeder.SeedAsync();

        Assert.Equal(0, second.Total);
        Assert.Equal(SampleData.Products.Count, (await _db.Products.GetAllAsync()).Count);
    }
}
