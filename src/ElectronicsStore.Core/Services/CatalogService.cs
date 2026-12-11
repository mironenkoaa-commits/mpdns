using ElectronicsStore.Core.Data;
using ElectronicsStore.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace ElectronicsStore.Core.Services;

/// <summary>Варианты сортировки каталога.</summary>
public enum ProductSort
{
    NameAsc = 0,
    PriceAsc = 1,
    PriceDesc = 2,
    Newest = 3
}

/// <summary>Фильтр каталога.</summary>
public record CatalogFilter(string? SearchText = null, int? CategoryId = null, ProductSort Sort = ProductSort.NameAsc);

/// <summary>Чтение каталога товаров.</summary>
public class CatalogService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public CatalogService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<List<Category>> GetCategoriesAsync(CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        return await db.Categories
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    /// <summary>
    /// Возвращает товары каталога по фильтру. Поиск выполняется без учёта регистра
    /// в памяти приложения: SQLite без ICU не приводит кириллицу к нижнему регистру.
    /// </summary>
    public async Task<List<Product>> GetProductsAsync(CatalogFilter filter, CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);

        var query = db.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive)
            .AsNoTracking();

        if (filter.CategoryId is > 0)
            query = query.Where(p => p.CategoryId == filter.CategoryId.Value);

        var products = await query.ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(filter.SearchText))
        {
            var search = filter.SearchText.Trim();
            products = products
                .Where(p => p.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                            || p.Brand.Contains(search, StringComparison.OrdinalIgnoreCase)
                            || p.Model.Contains(search, StringComparison.OrdinalIgnoreCase)
                            || (p.Category?.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        products = filter.Sort switch
        {
            ProductSort.PriceAsc => products.OrderBy(p => p.Price).ToList(),
            ProductSort.PriceDesc => products.OrderByDescending(p => p.Price).ToList(),
            ProductSort.Newest => products.OrderByDescending(p => p.CreatedAt).ToList(),
            _ => products.OrderBy(p => p.Name).ToList()
        };

        return products;
    }

    public async Task<Product?> GetProductAsync(int id, CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        return await db.Products
            .Include(p => p.Category)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }
}
