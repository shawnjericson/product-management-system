using System.Globalization;
using ProductManagement.Models;
using ProductManagement.Services;

namespace ProductManagement.Cli;

/// <summary>Chế độ tương tác: menu cho Bài 2 và Bài 3.</summary>
public sealed class MenuApp
{
    private readonly CategoryService _categories;
    private readonly SupplierService _suppliers;
    private readonly ProductService _products;
    private readonly ProductQueries _queries;
    private readonly DatabaseSeeder _seeder;
    private readonly ConsoleIO _io;
    private readonly IReadOnlyList<MenuItem> _items;

    public MenuApp(
        CategoryService categories,
        SupplierService suppliers,
        ProductService products,
        ProductQueries queries,
        DatabaseSeeder seeder,
        ConsoleIO io)
    {
        _categories = categories;
        _suppliers = suppliers;
        _products = products;
        _queries = queries;
        _seeder = seeder;
        _io = io;

        _items =
        [
            new("1", "Danh mục", "Thêm danh mục", AddCategoryAsync),
            new("2", "Danh mục", "Hiển thị danh mục", ShowCategoriesAsync),
            new("3", "Nhà cung cấp", "Thêm nhà cung cấp", AddSupplierAsync),
            new("4", "Nhà cung cấp", "Hiển thị nhà cung cấp", ShowSuppliersAsync),
            new("5", "Sản phẩm", "Thêm sản phẩm", AddProductAsync),
            new("6", "Sản phẩm", "Xem danh sách sản phẩm", ShowProductsAsync),
            new("7", "Sản phẩm", "Xem chi tiết sản phẩm", ShowProductDetailAsync),
            new("8", "Sản phẩm", "Sửa sản phẩm", UpdateProductAsync),
            new("9", "Sản phẩm", "Xóa sản phẩm", DeleteProductAsync),
            new("10", "Truy vấn LINQ", "Tìm sản phẩm theo tên", SearchByNameAsync),
            new("11", "Truy vấn LINQ", "Lọc sản phẩm theo khoảng giá", FilterByPriceAsync),
            new("12", "Truy vấn LINQ", "Sản phẩm kèm tên danh mục và nhà cung cấp", ShowWithNamesAsync),
            new("13", "Truy vấn LINQ", "Thống kê sản phẩm theo danh mục", ShowStatisticsAsync),
            new("14", "Truy vấn LINQ", "Tổng giá trị hàng tồn kho", ShowInventoryValueAsync),
            new("15", "Khác", "Thêm dữ liệu mẫu", SeedAsync),
        ];
    }

    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            PrintMenu();

            try
            {
                string choice = _io.ReadLine("Chọn chức năng: ").Trim();
                if (choice == "0")
                {
                    _io.WriteLine("Tạm biệt!");
                    return ExitCodes.Success;
                }

                MenuItem? item = _items.FirstOrDefault(menuItem => menuItem.Key == choice);
                if (item is null)
                {
                    _io.Error("Lựa chọn không hợp lệ.");
                    continue;
                }

                _io.Heading(item.Title);
                await ErrorHandling.RunAsync(_io, () => item.Handler(cancellationToken));
            }
            catch (InputEndedException)
            {
                return ExitCodes.Success;
            }
        }
    }

    private void PrintMenu()
    {
        _io.WriteLine();
        _io.WriteLine("============ QUẢN LÝ SẢN PHẨM ============");
        foreach (IGrouping<string, MenuItem> group in _items.GroupBy(item => item.Group))
        {
            _io.WriteLine($" {group.Key}");
            foreach (MenuItem item in group)
            {
                _io.WriteLine($"  {item.Key,3}. {item.Title}");
            }
        }

        _io.WriteLine("    0. Thoát");
        _io.WriteLine("==========================================");
    }

    // ---------------------------------------------------------------- Danh mục, nhà cung cấp

    private async Task AddCategoryAsync(CancellationToken ct)
    {
        string name = _io.ReadText("Tên danh mục", value => Rules.CheckName(value, Category.NameMaxLength));
        Category created = await _categories.CreateAsync(name, ct);
        _io.Success($"Đã thêm danh mục '{created.Name}' (Id = {Id(created.Id)}).");
    }

    private async Task ShowCategoriesAsync(CancellationToken ct) =>
        Views.Categories(_io, await _categories.GetAllAsync(ct));

    private async Task AddSupplierAsync(CancellationToken ct)
    {
        string name = _io.ReadText("Tên nhà cung cấp", value => Rules.CheckName(value, Supplier.NameMaxLength));
        string phone = _io.ReadText("Số điện thoại", Rules.CheckPhone);
        Supplier created = await _suppliers.CreateAsync(name, phone, ct);
        _io.Success($"Đã thêm nhà cung cấp '{created.Name}' (Id = {Id(created.Id)}).");
    }

    private async Task ShowSuppliersAsync(CancellationToken ct) =>
        Views.Suppliers(_io, await _suppliers.GetAllAsync(ct));

    // ---------------------------------------------------------------- Sản phẩm

    private async Task AddProductAsync(CancellationToken ct)
    {
        if (await ReadProductAsync(current: null, ct) is not { } input)
        {
            return;
        }

        Product created = await _products.CreateAsync(input, ct);
        _io.Success($"Đã thêm sản phẩm '{created.Name}' (Id = {Id(created.Id)}).");
    }

    private async Task ShowProductsAsync(CancellationToken ct) =>
        Views.Products(_io, await _products.GetAllAsync(ct));

    private async Task ShowProductDetailAsync(CancellationToken ct)
    {
        if (await ReadExistingProductAsync(ct) is { } product)
        {
            Views.ProductDetail(_io, product);
        }
    }

    private async Task UpdateProductAsync(CancellationToken ct)
    {
        if (await ReadExistingProductAsync(ct) is not { } product)
        {
            return;
        }

        Views.ProductDetail(_io, product);
        _io.WriteLine("Nhập giá trị mới (nhấn Enter để giữ nguyên):");

        if (await ReadProductAsync(product, ct) is not { } input)
        {
            return;
        }

        await _products.UpdateAsync(product.Id, input, ct);
        Product updated = await _products.FindAsync(product.Id, ct)
            ?? throw new InvalidOperationException("Không đọc lại được sản phẩm sau khi sửa.");

        _io.Success("Đã cập nhật. Dữ liệu đọc lại từ database:");
        Views.ProductDetail(_io, updated);
    }

    private async Task DeleteProductAsync(CancellationToken ct)
    {
        if (await ReadExistingProductAsync(ct) is not { } product)
        {
            return;
        }

        Views.ProductDetail(_io, product);
        if (!_io.Confirm($"Xóa sản phẩm '{product.Name}'?"))
        {
            _io.WriteLine("Đã hủy thao tác xóa.");
            return;
        }

        await _products.DeleteAsync(product.Id, ct);
        bool stillThere = await _products.FindAsync(product.Id, ct) is not null;
        if (stillThere)
        {
            throw new InvalidOperationException("Sản phẩm vẫn còn trong database sau khi xóa.");
        }

        _io.Success($"Đã xóa sản phẩm Id = {Id(product.Id)}.");
    }

    // ---------------------------------------------------------------- Truy vấn LINQ

    private async Task SearchByNameAsync(CancellationToken ct)
    {
        string keyword = _io.ReadText("Từ khóa", value => value.Length == 0 ? "Từ khóa không được để trống." : null);
        Views.ProductViews(_io, await _queries.SearchByNameAsync(keyword, ct));
    }

    private async Task FilterByPriceAsync(CancellationToken ct)
    {
        decimal min = _io.ReadMoney("Giá từ", value => value < 0 ? "Giá không được âm." : null);
        decimal max = _io.ReadMoney("Giá đến", value => value < min ? "Giá đến phải lớn hơn hoặc bằng giá từ." : null);
        Views.ProductViews(_io, await _queries.FilterByPriceAsync(min, max, ct));
    }

    private async Task ShowWithNamesAsync(CancellationToken ct) =>
        Views.ProductViews(_io, await _queries.GetWithCategoryAndSupplierAsync(ct));

    private async Task ShowStatisticsAsync(CancellationToken ct) =>
        Views.Statistics(_io, await _queries.GetCategoryStatisticsAsync(ct));

    private async Task ShowInventoryValueAsync(CancellationToken ct)
    {
        decimal total = await _queries.GetInventoryValueAsync(ct);
        _io.WriteLine($"Tổng giá trị hàng tồn kho (Σ Giá × Số lượng): {ConsoleIO.Money(total)}");
    }

    private async Task SeedAsync(CancellationToken ct)
    {
        SeedSummary summary = await _seeder.SeedAsync(ct);
        _io.Success(summary.Total == 0
            ? "Dữ liệu mẫu đã có sẵn, không thêm gì mới."
            : $"Đã thêm {summary.Categories} danh mục, {summary.Suppliers} nhà cung cấp, {summary.Products} sản phẩm.");
    }

    // ---------------------------------------------------------------- Nhập liệu

    private async Task<Product?> ReadExistingProductAsync(CancellationToken ct)
    {
        int id = _io.ReadInt("Id sản phẩm", value => value > 0 ? null : "Id phải lớn hơn 0.");
        Product? product = await _products.FindAsync(id, ct);
        if (product is null)
        {
            _io.Error($"Không tìm thấy sản phẩm Id = {Id(id)}.");
        }

        return product;
    }

    /// <summary>Nhập thông tin sản phẩm; <paramref name="current"/> khác null nghĩa là đang sửa.</summary>
    private async Task<ProductInput?> ReadProductAsync(Product? current, CancellationToken ct)
    {
        IReadOnlyList<Category> categories = await _categories.GetAllAsync(ct);
        IReadOnlyList<Supplier> suppliers = await _suppliers.GetAllAsync(ct);
        if (categories.Count == 0 || suppliers.Count == 0)
        {
            _io.Error("Cần có ít nhất một danh mục và một nhà cung cấp trước khi thêm sản phẩm.");
            return null;
        }

        string name = _io.ReadText(
            "Tên sản phẩm", value => Rules.CheckName(value, Product.NameMaxLength), current?.Name);
        decimal price = _io.ReadMoney("Giá", Rules.CheckPrice, current?.Price);
        int quantity = _io.ReadInt("Số lượng", Rules.CheckQuantity, current?.Quantity);

        _io.WriteLine("Danh mục: " + string.Join(", ", categories.Select(c => $"{Id(c.Id)}. {c.Name}")));
        int categoryId = _io.ReadInt(
            "Id danh mục",
            value => categories.Any(c => c.Id == value) ? null : "Danh mục không tồn tại.",
            current?.CategoryId);

        _io.WriteLine("Nhà cung cấp: " + string.Join(", ", suppliers.Select(s => $"{Id(s.Id)}. {s.Name}")));
        int supplierId = _io.ReadInt(
            "Id nhà cung cấp",
            value => suppliers.Any(s => s.Id == value) ? null : "Nhà cung cấp không tồn tại.",
            current?.SupplierId);

        return new ProductInput(name, price, quantity, categoryId, supplierId);
    }

    private static string Id(int id) => id.ToString(CultureInfo.InvariantCulture);

    private sealed record MenuItem(string Key, string Group, string Title, Func<CancellationToken, Task> Handler);
}
