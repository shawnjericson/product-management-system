using ProductManagement.Data;

namespace ProductManagement.Services;

/// <summary>Số bản ghi mẫu được thêm mới trong một lần seed.</summary>
public readonly record struct SeedSummary(int Categories, int Suppliers, int Products)
{
    public int Total => Categories + Suppliers + Products;
}

/// <summary>
/// Thêm dữ liệu mẫu qua các service (nên đi qua cùng kiểm tra dữ liệu).
/// Idempotent: bản ghi đã có (so theo tên) thì bỏ qua, chạy lại không tạo trùng.
/// </summary>
public sealed class DatabaseSeeder(
    CategoryService categories,
    SupplierService suppliers,
    ProductService products)
{
    public async Task<SeedSummary> SeedAsync(CancellationToken cancellationToken = default)
    {
        int newCategories = 0;
        foreach (string name in SampleData.Categories)
        {
            if (await categories.FindByNameAsync(name, cancellationToken) is null)
            {
                await categories.CreateAsync(name, cancellationToken);
                newCategories++;
            }
        }

        int newSuppliers = 0;
        foreach (SampleSupplier sample in SampleData.Suppliers)
        {
            if (await suppliers.FindByNameAsync(sample.Name, cancellationToken) is null)
            {
                await suppliers.CreateAsync(sample.Name, sample.Phone, cancellationToken);
                newSuppliers++;
            }
        }

        int newProducts = 0;
        foreach (SampleProduct sample in SampleData.Products)
        {
            if (await products.FindByNameAsync(sample.Name, cancellationToken) is not null)
            {
                continue;
            }

            // Lấy Id thực của danh mục và nhà cung cấp từ database, không ghi cứng
            var category = await categories.FindByNameAsync(sample.CategoryName, cancellationToken)
                ?? throw new InvalidOperationException($"Thiếu danh mục '{sample.CategoryName}'.");
            var supplier = await suppliers.FindByNameAsync(sample.SupplierName, cancellationToken)
                ?? throw new InvalidOperationException($"Thiếu nhà cung cấp '{sample.SupplierName}'.");

            await products.CreateAsync(
                new ProductInput(sample.Name, sample.Price, sample.Quantity, category.Id, supplier.Id),
                cancellationToken);
            newProducts++;
        }

        return new SeedSummary(newCategories, newSuppliers, newProducts);
    }
}
