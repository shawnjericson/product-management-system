using ProductManagement.Cli;

namespace ProductManagement.Tests;

/// <summary>Chạy menu và chế độ demo với đầu vào giả lập, kiểm tra kết quả in ra.</summary>
public sealed class CliTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    public void Dispose()
    {
        _db.Dispose();
        _output.Dispose();
        _error.Dispose();
    }

    private MenuApp CreateMenu(params string[] lines)
    {
        var io = new ConsoleIO(new StringReader(string.Join(Environment.NewLine, lines)), _output, _error);
        return new MenuApp(_db.Categories, _db.Suppliers, _db.Products, _db.Queries, _db.Seeder, io);
    }

    [Fact]
    public async Task Menu_AddAndListCategory()
    {
        int exitCode = await CreateMenu("1", "Đồ gia dụng", "2", "0").RunAsync(CancellationToken.None);

        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Contains("Đã thêm danh mục 'Đồ gia dụng'", _output.ToString(), StringComparison.Ordinal);
        Assert.Contains("| Đồ gia dụng", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Menu_InvalidInput_IsRejectedAndAskedAgain()
    {
        await CreateMenu("15", "5", "Nồi chiên", "0", "2490000", "-1", "4", "1", "1", "0").RunAsync(CancellationToken.None);

        string errors = _error.ToString();
        Assert.Contains("Giá sản phẩm phải lớn hơn 0.", errors, StringComparison.Ordinal);
        Assert.Contains("Số lượng không được âm.", errors, StringComparison.Ordinal);
        Assert.Contains("Đã thêm sản phẩm 'Nồi chiên'", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Menu_EndOfInput_ExitsGracefully()
    {
        int exitCode = await CreateMenu("2").RunAsync(CancellationToken.None);

        Assert.Equal(ExitCodes.Success, exitCode);
    }

    [Fact]
    public async Task Menu_BusinessError_DoesNotStopProgram()
    {
        await CreateMenu("1", "Laptop", "1", "Laptop", "2", "0").RunAsync(CancellationToken.None);

        Assert.Contains("Danh mục 'Laptop' đã tồn tại.", _error.ToString(), StringComparison.Ordinal);
        Assert.Contains("Tạm biệt!", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Demo_RunsEveryRequirement()
    {
        var io = new ConsoleIO(TextReader.Null, _output, _error);
        var demo = new DemoRunner(_db.Categories, _db.Suppliers, _db.Products, _db.Queries, _db.Seeder, io);

        int exitCode = await demo.RunAsync(CancellationToken.None);

        string output = _output.ToString();
        Assert.Equal(ExitCodes.Success, exitCode);
        Assert.Contains("872.540.000 ₫", output, StringComparison.Ordinal);
        Assert.Contains("Demo hoàn tất.", output, StringComparison.Ordinal);
        Assert.Null(await _db.Products.FindByNameAsync(DemoRunner.DemoProductName));
    }
}
