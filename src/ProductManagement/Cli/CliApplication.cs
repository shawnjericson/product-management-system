using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProductManagement.Data;
using ProductManagement.Services;

namespace ProductManagement.Cli;

/// <summary>
/// Điểm vào: tạo database (Bài 1) rồi chạy chế độ được chọn.
/// <list type="bullet">
/// <item><c>(không tham số)</c> menu tương tác</item>
/// <item><c>demo</c> chạy tự động toàn bộ yêu cầu</item>
/// <item><c>seed</c> chỉ thêm dữ liệu mẫu</item>
/// </list>
/// </summary>
public sealed partial class CliApplication(
    IDbContextFactory<AppDbContext> dbFactory,
    MenuApp menu,
    DemoRunner demo,
    DatabaseSeeder seeder,
    ConsoleIO io,
    ILogger<CliApplication> logger)
{
    public async Task<int> RunAsync(IReadOnlyList<string> args, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(args);
        string mode = args.Count > 0 ? args[0] : "menu";

        if (Is(mode, "help") || Is(mode, "--help") || Is(mode, "-h") || Is(mode, "/?"))
        {
            PrintUsage();
            return ExitCodes.Success;
        }

        if (!Is(mode, "menu") && !Is(mode, "demo") && !Is(mode, "seed"))
        {
            io.Error($"Chế độ không hợp lệ: '{mode}'.");
            PrintUsage();
            return ExitCodes.Usage;
        }

        try
        {
            await CreateDatabaseAsync(cancellationToken);

            if (Is(mode, "demo"))
            {
                return await demo.RunAsync(cancellationToken);
            }

            if (Is(mode, "seed"))
            {
                SeedSummary summary = await seeder.SeedAsync(cancellationToken);
                io.Success($"Đã thêm {summary.Categories} danh mục, {summary.Suppliers} nhà cung cấp, {summary.Products} sản phẩm.");
                return ExitCodes.Success;
            }

            return await menu.RunAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            io.Error("Đã hủy theo yêu cầu.");
            return ExitCodes.Cancelled;
        }
        catch (Exception ex) when (ErrorHandling.IsExpected(ex))
        {
            LogFailure(logger, ex);
            io.Error(ErrorHandling.Describe(ex));
            return ex is Microsoft.Data.SqlClient.SqlException or Microsoft.EntityFrameworkCore.Storage.RetryLimitExceededException
                ? ExitCodes.DatabaseUnavailable
                : ExitCodes.Failure;
        }
    }

    // Bài 1: tạo database và các bảng bằng EnsureCreated()
    private async Task CreateDatabaseAsync(CancellationToken cancellationToken)
    {
        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        bool created = await db.Database.EnsureCreatedAsync(cancellationToken);

        io.WriteLine(created
            ? $"Đã tạo database '{db.Database.GetDbConnection().Database}' với các bảng Categories, Suppliers, Products."
            : $"Đã kết nối database '{db.Database.GetDbConnection().Database}'.");
    }

    private void PrintUsage()
    {
        io.WriteLine("Cách dùng:");
        io.WriteLine("  dotnet run --project src/ProductManagement            Menu tương tác");
        io.WriteLine("  dotnet run --project src/ProductManagement -- demo    Chạy tự động toàn bộ yêu cầu");
        io.WriteLine("  dotnet run --project src/ProductManagement -- seed    Chỉ thêm dữ liệu mẫu");
    }

    private static bool Is(string input, string mode) => string.Equals(input, mode, StringComparison.OrdinalIgnoreCase);

    // Chi tiết lỗi (stack trace) chỉ hiện khi bật log mức Debug
    [LoggerMessage(EventId = 1, Level = LogLevel.Debug, Message = "Chương trình dừng do lỗi.")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
