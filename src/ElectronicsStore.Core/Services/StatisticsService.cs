using ElectronicsStore.Core.Data;
using ElectronicsStore.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace ElectronicsStore.Core.Services;

/// <summary>Сводные показатели для административной панели.</summary>
public record ShopSummary(
    int ProductsCount,
    int OrdersCount,
    int NewOrdersCount,
    decimal Revenue,
    IReadOnlyList<TopProduct> TopProducts);

public record TopProduct(string Name, int Quantity, decimal Revenue);

/// <summary>Расчёт статистики магазина.</summary>
public class StatisticsService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public StatisticsService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<ShopSummary> GetSummaryAsync(CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);

        var productsCount = await db.Products.CountAsync(ct);
        var orders = await db.Orders.Include(o => o.Items).AsNoTracking().ToListAsync(ct);

        var paidOrders = orders
            .Where(o => o.Status is OrderStatus.Paid or OrderStatus.Shipped or OrderStatus.Completed)
            .ToList();

        var topProducts = orders
            .Where(o => o.Status != OrderStatus.Cancelled)
            .SelectMany(o => o.Items)
            .GroupBy(i => i.ProductName)
            .Select(g => new TopProduct(g.Key, g.Sum(i => i.Quantity), g.Sum(i => i.Sum)))
            .OrderByDescending(p => p.Quantity)
            .Take(5)
            .ToList();

        return new ShopSummary(
            productsCount,
            orders.Count,
            orders.Count(o => o.Status == OrderStatus.New),
            paidOrders.Sum(o => o.Total),
            topProducts);
    }
}
