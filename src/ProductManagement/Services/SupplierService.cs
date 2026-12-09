using Microsoft.EntityFrameworkCore;
using ProductManagement.Data;
using ProductManagement.Models;

namespace ProductManagement.Services;

/// <summary>Thêm và hiển thị nhà cung cấp (Bài 2).</summary>
public sealed class SupplierService(IDbContextFactory<AppDbContext> dbFactory)
{
    public async Task<IReadOnlyList<Supplier>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Suppliers
            .AsNoTracking()
            .OrderBy(supplier => supplier.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Supplier?> FindByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        Rules.Ensure(Rules.CheckName(name, Supplier.NameMaxLength), nameof(name));
        string normalized = name.Trim();

        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Suppliers
            .AsNoTracking()
            .SingleOrDefaultAsync(supplier => supplier.Name == normalized, cancellationToken);
    }

    public async Task<Supplier> CreateAsync(string name, string phone, CancellationToken cancellationToken = default)
    {
        Rules.Ensure(Rules.CheckName(name, Supplier.NameMaxLength), nameof(name));
        Rules.Ensure(Rules.CheckPhone(phone), nameof(phone));
        string normalizedName = name.Trim();

        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        if (await db.Suppliers.AnyAsync(supplier => supplier.Name == normalizedName, cancellationToken))
        {
            throw new InvalidOperationException($"Nhà cung cấp '{normalizedName}' đã tồn tại.");
        }

        var supplier = new Supplier { Name = normalizedName, Phone = phone.Trim() };
        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync(cancellationToken);
        return supplier;
    }
}
