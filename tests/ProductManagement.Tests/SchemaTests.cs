using Microsoft.EntityFrameworkCore;
using ProductManagement.Data;
using ProductManagement.Models;

namespace ProductManagement.Tests;

/// <summary>
/// Kiểm tra script CREATE TABLE mà EF Core sinh cho SQL Server (không cần kết nối thật),
/// và các ràng buộc ở mức database.
/// </summary>
public sealed class SchemaTests
{
    private static readonly Lazy<string> SqlServerScript = new(() =>
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=unused;Database=unused")
            .Options;

        using var db = new AppDbContext(options);
        return db.Database.GenerateCreateScript();
    });

    [Theory]
    [InlineData("CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])")]
    [InlineData("CONSTRAINT [PK_Suppliers] PRIMARY KEY ([Id])")]
    [InlineData("CONSTRAINT [PK_Products] PRIMARY KEY ([Id])")]
    [InlineData("[Price] decimal(18,2) NOT NULL")]
    [InlineData("[Phone] varchar(20) NOT NULL")]
    [InlineData("CHECK ([Price] > 0)")]
    [InlineData("CHECK ([Quantity] >= 0)")]
    [InlineData("CONSTRAINT [FK_Products_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id])")]
    [InlineData("CONSTRAINT [FK_Products_Suppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [Suppliers] ([Id])")]
    [InlineData("CREATE UNIQUE INDEX [IX_Categories_Name] ON [Categories] ([Name])")]
    [InlineData("CREATE UNIQUE INDEX [IX_Suppliers_Name] ON [Suppliers] ([Name])")]
    public void SqlServerScript_Contains(string expected) =>
        Assert.Contains(expected, SqlServerScript.Value, StringComparison.Ordinal);

    [Fact]
    public void SqlServerScript_HasNoCascadeDelete() =>
        Assert.DoesNotContain("ON DELETE CASCADE", SqlServerScript.Value, StringComparison.Ordinal);

    [Fact]
    public async Task Database_RejectsInvalidPrice_EvenWithoutServiceValidation()
    {
        using var database = new TestDatabase();
        await using AppDbContext db = database.CreateDbContext();

        db.Products.Add(new Product
        {
            Name = "Bỏ qua service",
            Price = 0m,
            Quantity = 1,
            Category = new Category { Name = "Laptop" },
            Supplier = new Supplier { Name = "Sao Việt Distribution", Phone = "0901000001" },
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
