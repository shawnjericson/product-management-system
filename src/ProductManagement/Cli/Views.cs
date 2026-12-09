using System.Globalization;
using ProductManagement.Models;
using ProductManagement.Services;

namespace ProductManagement.Cli;

/// <summary>Cách hiển thị từng loại dữ liệu, dùng chung cho menu và chế độ demo.</summary>
public static class Views
{
    private static string Id(int id) => id.ToString(CultureInfo.InvariantCulture);

    public static void Categories(ConsoleIO io, IReadOnlyList<Category> categories) =>
        TableWriter.Write(
            io,
            [new("Id", AlignRight: true), new("Tên danh mục")],
            categories.Select(category => (IReadOnlyList<string>)[Id(category.Id), category.Name]));

    public static void Suppliers(ConsoleIO io, IReadOnlyList<Supplier> suppliers) =>
        TableWriter.Write(
            io,
            [new("Id", AlignRight: true), new("Tên nhà cung cấp"), new("Điện thoại")],
            suppliers.Select(supplier => (IReadOnlyList<string>)[Id(supplier.Id), supplier.Name, supplier.Phone]));

    public static void Products(ConsoleIO io, IReadOnlyList<Product> products) =>
        TableWriter.Write(
            io,
            [new("Id", AlignRight: true), new("Tên sản phẩm"), new("Giá", AlignRight: true), new("Số lượng", AlignRight: true)],
            products.Select(product => (IReadOnlyList<string>)
                [Id(product.Id), product.Name, ConsoleIO.Money(product.Price), ConsoleIO.Number(product.Quantity)]));

    public static void ProductViews(ConsoleIO io, IReadOnlyList<ProductView> products) =>
        TableWriter.Write(
            io,
            [
                new("Id", AlignRight: true), new("Tên sản phẩm"), new("Giá", AlignRight: true),
                new("Số lượng", AlignRight: true), new("Danh mục"), new("Nhà cung cấp"),
            ],
            products.Select(product => (IReadOnlyList<string>)
            [
                Id(product.Id), product.Name, ConsoleIO.Money(product.Price),
                ConsoleIO.Number(product.Quantity), product.CategoryName, product.SupplierName,
            ]));

    public static void Statistics(ConsoleIO io, IReadOnlyList<CategoryStatistic> statistics) =>
        TableWriter.Write(
            io,
            [
                new("Danh mục"), new("Số mặt hàng", AlignRight: true),
                new("Tổng số lượng", AlignRight: true), new("Giá trị tồn kho", AlignRight: true),
            ],
            statistics.Select(stat => (IReadOnlyList<string>)
            [
                stat.CategoryName, ConsoleIO.Number(stat.ProductCount),
                ConsoleIO.Number(stat.TotalQuantity), ConsoleIO.Money(stat.InventoryValue),
            ]));

    public static void ProductDetail(ConsoleIO io, Product product)
    {
        ArgumentNullException.ThrowIfNull(io);
        ArgumentNullException.ThrowIfNull(product);

        io.WriteLine($"  Id           : {Id(product.Id)}");
        io.WriteLine($"  Tên          : {product.Name}");
        io.WriteLine($"  Giá          : {ConsoleIO.Money(product.Price)}");
        io.WriteLine($"  Số lượng     : {ConsoleIO.Number(product.Quantity)}");
        io.WriteLine($"  Danh mục     : {product.Category.Name} (Id = {Id(product.CategoryId)})");
        io.WriteLine($"  Nhà cung cấp : {product.Supplier.Name} (Id = {Id(product.SupplierId)})");
        io.WriteLine($"  Thành tiền   : {ConsoleIO.Money(product.Price * product.Quantity)}");
    }
}
