using ElectronicsStore.Core.Common;
using ElectronicsStore.Core.Data;
using ElectronicsStore.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace ElectronicsStore.Core.Services;

/// <summary>Административное управление товарами и категориями.</summary>
public class CatalogAdminService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public CatalogAdminService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<List<Product>> GetAllProductsAsync(string? search = null, CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        var query = db.Products.Include(p => p.Category).AsNoTracking();

        var products = await query.ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            products = products
                .Where(p => p.Name.Contains(text, StringComparison.OrdinalIgnoreCase)
                            || p.Brand.Contains(text, StringComparison.OrdinalIgnoreCase)
                            || (p.Category?.Name.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        return products.OrderBy(p => p.Name).ToList();
    }

    public async Task<List<Category>> GetAllCategoriesAsync(CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        return await db.Categories
            .Include(c => c.Products)
            .OrderBy(c => c.Name)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<Product> SaveProductAsync(Product product, CancellationToken ct = default)
    {
        ValidateProduct(product);

        await using var db = await _contextFactory.CreateDbContextAsync(ct);

        if (!await db.Categories.AnyAsync(c => c.Id == product.CategoryId, ct))
            throw new DomainException("Выберите категорию товара.");

        if (product.Id == 0)
        {
            product.CreatedAt = DateTime.Now;
            db.Products.Add(product);
        }
        else
        {
            var existing = await db.Products.FirstOrDefaultAsync(p => p.Id == product.Id, ct)
                ?? throw new DomainException("Товар не найден.");

            existing.Name = product.Name.Trim();
            existing.Brand = product.Brand.Trim();
            existing.Model = product.Model.Trim();
            existing.Description = product.Description.Trim();
            existing.CategoryId = product.CategoryId;
            existing.Price = product.Price;
            existing.Stock = product.Stock;
            existing.IsActive = product.IsActive;
            product = existing;
        }

        await db.SaveChangesAsync(ct);
        return product;
    }

    public async Task DeleteProductAsync(int productId, CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct)
            ?? throw new DomainException("Товар не найден.");

        if (await db.OrderItems.AnyAsync(i => i.ProductId == productId, ct))
            throw new DomainException(
                "Товар присутствует в заказах, поэтому удалить его нельзя. Снимите его с продажи.");

        db.Products.Remove(product);
        await db.SaveChangesAsync(ct);
    }

    public async Task<Category> SaveCategoryAsync(Category category, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(category.Name))
            throw new DomainException("Укажите название категории.");
        if (category.Name.Trim().Length > 80)
            throw new DomainException("Название категории не должно превышать 80 символов.");

        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        var name = category.Name.Trim();

        if (await db.Categories.AnyAsync(c => c.Name == name && c.Id != category.Id, ct))
            throw new DomainException("Категория с таким названием уже существует.");

        if (category.Id == 0)
        {
            category.Name = name;
            db.Categories.Add(category);
        }
        else
        {
            var existing = await db.Categories.FirstOrDefaultAsync(c => c.Id == category.Id, ct)
                ?? throw new DomainException("Категория не найдена.");

            existing.Name = name;
            existing.Description = category.Description.Trim();
            existing.IsActive = category.IsActive;
            category = existing;
        }

        await db.SaveChangesAsync(ct);
        return category;
    }

    public async Task DeleteCategoryAsync(int categoryId, CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == categoryId, ct)
            ?? throw new DomainException("Категория не найдена.");

        if (await db.Products.AnyAsync(p => p.CategoryId == categoryId, ct))
            throw new DomainException("В категории есть товары, поэтому удалить её нельзя.");

        db.Categories.Remove(category);
        await db.SaveChangesAsync(ct);
    }

    private static void ValidateProduct(Product product)
    {
        if (string.IsNullOrWhiteSpace(product.Name))
            throw new DomainException("Укажите наименование товара.");
        if (product.Name.Trim().Length > 120)
            throw new DomainException("Наименование не должно превышать 120 символов.");
        if (product.Price <= 0)
            throw new DomainException("Цена должна быть больше нуля.");
        if (product.Stock < 0)
            throw new DomainException("Остаток на складе не может быть отрицательным.");
        if (product.CategoryId <= 0)
            throw new DomainException("Выберите категорию товара.");
    }
}
