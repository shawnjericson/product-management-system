using ProductManagement.Data;
using ProductManagement.Models;
using ProductManagement.Services;

namespace ProductManagement.Cli;

/// <summary>
/// Chế độ <c>demo</c>: chạy tự động toàn bộ yêu cầu Bài 2, Bài 3 và các ràng buộc,
/// in kết quả ra màn hình. Dùng để kiểm tra nhanh hoặc chấm bài, không cần nhập liệu.
/// </summary>
public sealed class DemoRunner(
    CategoryService categories,
    SupplierService suppliers,
    ProductService products,
    ProductQueries queries,
    DatabaseSeeder seeder,
    ConsoleIO io)
{
    internal const string DemoProductName = "Sản phẩm demo CRUD";

    public async Task<int> RunAsync(CancellationToken ct)
    {
        await ManageDataAsync(ct);
        await RunQueriesAsync(ct);
        await CheckConstraintsAsync(ct);

        io.WriteLine();
        io.Success("Demo hoàn tất.");
        return ExitCodes.Success;
    }

    // ---------------------------------------------------------------- Bài 2

    private async Task ManageDataAsync(CancellationToken ct)
    {
        io.Heading("Bài 2 · Thêm dữ liệu mẫu");
        SeedSummary summary = await seeder.SeedAsync(ct);
        io.WriteLine(summary.Total == 0
            ? "Dữ liệu mẫu đã có sẵn, không thêm gì mới (seed không tạo bản ghi trùng)."
            : $"Đã thêm {summary.Categories} danh mục, {summary.Suppliers} nhà cung cấp, {summary.Products} sản phẩm.");

        io.Heading("Bài 2 · Hiển thị danh mục");
        Views.Categories(io, await categories.GetAllAsync(ct));

        io.Heading("Bài 2 · Hiển thị nhà cung cấp");
        Views.Suppliers(io, await suppliers.GetAllAsync(ct));

        io.Heading("Bài 2 · Thêm, xem, sửa, xóa sản phẩm");
        await RemoveLeftoverDemoProductAsync(ct);

        Category laptop = await categories.FindByNameAsync(SampleData.Laptop, ct)
            ?? throw new InvalidOperationException("Thiếu danh mục mẫu Laptop.");
        Supplier saoViet = await suppliers.FindByNameAsync(SampleData.SaoViet, ct)
            ?? throw new InvalidOperationException("Thiếu nhà cung cấp mẫu.");
        Supplier hoaBinh = await suppliers.FindByNameAsync(SampleData.HoaBinh, ct)
            ?? throw new InvalidOperationException("Thiếu nhà cung cấp mẫu.");

        Product created = await products.CreateAsync(
            new ProductInput(DemoProductName, 10_000_000m, 3, laptop.Id, saoViet.Id), ct);
        io.Success($"THÊM  · Id = {created.Id}");
        Views.ProductDetail(io, await ReadBackAsync(created.Id, ct));

        await products.UpdateAsync(
            created.Id, new ProductInput(DemoProductName, 9_500_000m, 7, laptop.Id, hoaBinh.Id), ct);
        io.Success("SỬA  · giá 10.000.000 → 9.500.000, số lượng 3 → 7, đổi nhà cung cấp. Đọc lại:");
        Views.ProductDetail(io, await ReadBackAsync(created.Id, ct));

        await products.DeleteAsync(created.Id, ct);
        bool gone = await products.FindAsync(created.Id, ct) is null;
        if (!gone)
        {
            throw new InvalidOperationException("Sản phẩm demo vẫn còn sau khi xóa.");
        }

        io.Success($"XÓA  · Id = {created.Id} không còn trong database.");

        io.Heading("Bài 2 · Danh sách sản phẩm");
        Views.Products(io, await products.GetAllAsync(ct));
    }

    // ---------------------------------------------------------------- Bài 3

    private async Task RunQueriesAsync(CancellationToken ct)
    {
        io.Heading("Bài 3 · Tìm sản phẩm theo tên: \"laptop\"");
        Views.ProductViews(io, await queries.SearchByNameAsync("laptop", ct));

        io.Heading("Bài 3 · Lọc theo khoảng giá: 5.000.000 ₫ – 15.000.000 ₫");
        Views.ProductViews(io, await queries.FilterByPriceAsync(5_000_000m, 15_000_000m, ct));

        io.Heading("Bài 3 · Sản phẩm kèm tên danh mục và nhà cung cấp");
        Views.ProductViews(io, await queries.GetWithCategoryAndSupplierAsync(ct));

        io.Heading("Bài 3 · Thống kê sản phẩm theo danh mục");
        Views.Statistics(io, await queries.GetCategoryStatisticsAsync(ct));

        io.Heading("Bài 3 · Tổng giá trị hàng tồn kho");
        io.WriteLine($"Σ (Giá × Số lượng) = {ConsoleIO.Money(await queries.GetInventoryValueAsync(ct))}");
    }

    // ---------------------------------------------------------------- Ràng buộc

    private async Task CheckConstraintsAsync(CancellationToken ct)
    {
        io.Heading("Ràng buộc · Dữ liệu sai phải bị từ chối");

        Category laptop = await categories.FindByNameAsync(SampleData.Laptop, ct)
            ?? throw new InvalidOperationException("Thiếu danh mục mẫu Laptop.");
        Supplier saoViet = await suppliers.FindByNameAsync(SampleData.SaoViet, ct)
            ?? throw new InvalidOperationException("Thiếu nhà cung cấp mẫu.");

        (string Case, ProductInput Input)[] invalidInputs =
        [
            ("Giá = 0", new ProductInput("Sai giá", 0m, 1, laptop.Id, saoViet.Id)),
            ("Số lượng = -1", new ProductInput("Sai số lượng", 1_000_000m, -1, laptop.Id, saoViet.Id)),
            ("Danh mục Id = 9999", new ProductInput("Sai danh mục", 1_000_000m, 1, 9999, saoViet.Id)),
            ("Nhà cung cấp Id = 9999", new ProductInput("Sai nhà cung cấp", 1_000_000m, 1, laptop.Id, 9999)),
        ];

        foreach ((string testCase, ProductInput input) in invalidInputs)
        {
            try
            {
                await products.CreateAsync(input, ct);
                throw new InvalidOperationException($"Ràng buộc không hoạt động: {testCase} vẫn được lưu.");
            }
            catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException)
            {
                io.WriteLine($"  {testCase,-24} → bị từ chối: {ErrorHandling.Describe(ex)}");
            }
        }
    }

    private async Task<Product> ReadBackAsync(int id, CancellationToken ct) =>
        await products.FindAsync(id, ct)
            ?? throw new InvalidOperationException($"Không đọc lại được sản phẩm Id = {id}.");

    // Dọn sản phẩm demo còn sót nếu lần chạy trước bị dừng giữa chừng
    private async Task RemoveLeftoverDemoProductAsync(CancellationToken ct)
    {
        while (await products.FindByNameAsync(DemoProductName, ct) is { } leftover)
        {
            await products.DeleteAsync(leftover.Id, ct);
            io.WriteLine($"Dọn sản phẩm demo còn sót từ lần chạy trước (Id = {leftover.Id}).");
        }
    }
}
