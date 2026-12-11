using ElectronicsStore.Core.Common;
using ElectronicsStore.Core.Data;
using ElectronicsStore.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace ElectronicsStore.Core.Services;

/// <summary>Оформление и сопровождение заказов.</summary>
public class OrderService
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public OrderService(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    /// <summary>
    /// Создаёт заказ из позиций корзины: проверяет остатки, фиксирует цены
    /// на момент покупки и уменьшает остаток товаров на складе.
    /// </summary>
    public async Task<Order> CreateOrderAsync(
        int userId,
        IReadOnlyCollection<(int ProductId, int Quantity)> items,
        string deliveryAddress,
        string contactPhone,
        string? comment = null,
        CancellationToken ct = default)
    {
        if (items is null || items.Count == 0)
            throw new DomainException("Корзина пуста.");
        if (string.IsNullOrWhiteSpace(deliveryAddress) || deliveryAddress.Trim().Length < 5)
            throw new DomainException("Укажите адрес доставки (не менее 5 символов).");
        if (string.IsNullOrWhiteSpace(contactPhone) || contactPhone.Trim().Length < 5)
            throw new DomainException("Укажите контактный телефон.");

        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var ids = items.Select(i => i.ProductId).Distinct().ToList();
        var products = await db.Products.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        var order = new Order
        {
            UserId = userId,
            CreatedAt = DateTime.Now,
            Status = OrderStatus.New,
            DeliveryAddress = deliveryAddress.Trim(),
            ContactPhone = contactPhone.Trim(),
            Comment = comment?.Trim() ?? string.Empty
        };

        foreach (var (productId, quantity) in items)
        {
            if (quantity <= 0)
                throw new DomainException("Количество товара должно быть положительным.");
            if (!products.TryGetValue(productId, out var product))
                throw new DomainException("Товар не найден в каталоге.");
            if (!product.IsActive)
                throw new DomainException($"Товар «{product.Name}» снят с продажи.");
            if (product.Stock < quantity)
                throw new DomainException(
                    $"Недостаточно товара «{product.Name}» на складе: доступно {product.Stock} шт.");

            product.Stock -= quantity;
            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = quantity
            });
        }

        order.Total = order.Items.Sum(i => i.Sum);
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);

        order.Number = $"ORD-{order.CreatedAt:yyyy}-{order.Id:D6}";
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return order;
    }

    public async Task<List<Order>> GetUserOrdersAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        return await db.Orders
            .Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<List<Order>> GetAllOrdersAsync(CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        return await db.Orders
            .Include(o => o.Items)
            .Include(o => o.User)
            .OrderByDescending(o => o.CreatedAt)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    /// <summary>
    /// Меняет статус заказа. При отмене остатки товаров возвращаются на склад,
    /// повторная отмена уже отменённого заказа запрещена.
    /// </summary>
    public async Task UpdateStatusAsync(int orderId, OrderStatus status, CancellationToken ct = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(ct);
        var order = await db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new DomainException("Заказ не найден.");

        if (order.Status == status)
            return;
        if (order.Status == OrderStatus.Cancelled)
            throw new DomainException("Отменённый заказ нельзя изменить.");
        if (order.Status == OrderStatus.Completed)
            throw new DomainException("Выполненный заказ нельзя изменить.");

        if (status == OrderStatus.Cancelled)
        {
            var productIds = order.Items.Select(i => i.ProductId).ToList();
            var products = await db.Products.Where(p => productIds.Contains(p.Id)).ToListAsync(ct);
            foreach (var item in order.Items)
            {
                var product = products.FirstOrDefault(p => p.Id == item.ProductId);
                if (product is not null)
                    product.Stock += item.Quantity;
            }
        }

        order.Status = status;
        await db.SaveChangesAsync(ct);
    }
}
