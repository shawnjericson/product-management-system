using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ProductManagement.Data;
using ProductManagement.Services;

namespace ProductManagement.Tests;

/// <summary>
/// Database SQLite in-memory cho từng test: luôn sạch, chạy nhanh, không cần SQL Server.
/// Kèm sẵn các service dùng database này.
/// </summary>
public sealed class TestDatabase : IDbContextFactory<AppDbContext>, IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AppDbContext> _options;

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .ReplaceService<IModelCustomizer, SqliteDecimalModelCustomizer>()
            .Options;

        using AppDbContext db = CreateDbContext();
        db.Database.EnsureCreated();

        Categories = new CategoryService(this);
        Suppliers = new SupplierService(this);
        Products = new ProductService(this);
        Queries = new ProductQueries(this);
        Seeder = new DatabaseSeeder(Categories, Suppliers, Products);
    }

    public CategoryService Categories { get; }

    public SupplierService Suppliers { get; }

    public ProductService Products { get; }

    public ProductQueries Queries { get; }

    public DatabaseSeeder Seeder { get; }

    public AppDbContext CreateDbContext() => new(_options);

    public void Dispose() => _connection.Dispose();

    /// <summary>
    /// SQLite không có kiểu decimal (EF lưu dạng TEXT nên không SUM, ORDER BY hay so sánh số được).
    /// Chỉ trong test, lưu decimal thành REAL; các giá trị mẫu là số nguyên nên vẫn chính xác.
    /// SQL Server thật vẫn dùng decimal(18,2) như cấu hình gốc.
    /// </summary>
    private sealed class SqliteDecimalModelCustomizer(ModelCustomizerDependencies dependencies)
        : ModelCustomizer(dependencies)
    {
        public override void Customize(ModelBuilder modelBuilder, DbContext context)
        {
            base.Customize(modelBuilder, context);

            IEnumerable<IMutableProperty> decimals = modelBuilder.Model.GetEntityTypes()
                .SelectMany(entity => entity.GetProperties())
                .Where(property => property.ClrType == typeof(decimal));

            foreach (IMutableProperty property in decimals)
            {
                property.SetValueConverter(typeof(DecimalToDoubleConverter));
            }
        }
    }

    private sealed class DecimalToDoubleConverter() : ValueConverter<decimal, double>(
        value => (double)value,
        value => (decimal)value);
}
