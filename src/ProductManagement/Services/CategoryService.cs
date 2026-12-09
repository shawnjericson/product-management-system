using Microsoft.EntityFrameworkCore;
using ProductManagement.Data;
using ProductManagement.Models;

namespace ProductManagement.Services;

/// <summary>Thêm và hiển thị danh mục (Bài 2).</summary>
public sealed class CategoryService(IDbContextFactory<AppDbContext> dbFactory)
{
    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Categories
            .AsNoTracking()
            .OrderBy(category => category.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Category?> FindByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        Rules.Ensure(Rules.CheckName(name, Category.NameMaxLength), nameof(name));
        string normalized = name.Trim();

        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Categories
            .AsNoTracking()
            .SingleOrDefaultAsync(category => category.Name == normalized, cancellationToken);
    }

    public async Task<Category> CreateAsync(string name, CancellationToken cancellationToken = default)
    {
        Rules.Ensure(Rules.CheckName(name, Category.NameMaxLength), nameof(name));
        string normalized = name.Trim();

        await using AppDbContext db = await dbFactory.CreateDbContextAsync(cancellationToken);
        if (await db.Categories.AnyAsync(category => category.Name == normalized, cancellationToken))
        {
            throw new InvalidOperationException($"Danh mục '{normalized}' đã tồn tại.");
        }

        var category = new Category { Name = normalized };
        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        return category;
    }
}
