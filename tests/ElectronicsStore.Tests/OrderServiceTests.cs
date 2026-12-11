using ElectronicsStore.Core.Common;
using ElectronicsStore.Core.Models;
using ElectronicsStore.Core.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ElectronicsStore.Tests;

public class OrderServiceTests
{
    private static async Task<(int UserId, int ProductId)> PrepareAsync(TestDbFactory factory)
    {
        await using var db = factory.CreateDbContext();

        var user = new User
        {
            Login = "buyer",
            FullName = "Покупатель Тестовый",
            PasswordHash = "hash",
            PasswordSalt = "salt"
        };
        var category = new Category { Name = "Тестовая" };
        var product = new Product
        {
            Name = "Смартфон тестовый",
            Category = category,
            Price = 5000m,
            Stock = 10,
            IsActive = true
        };

        db.Users.Add(user);
        db.Products.Add(product);
        await db.SaveChangesAsync();

        return (user.Id, product.Id);
    }

    [Fact]
    public async Task CreateOrder_CalculatesTotalAndDecreasesStock()
    {
        using var factory = new TestDbFactory();
        var (userId, productId) = await PrepareAsync(factory);
        var service = new OrderService(factory);

        var order = await service.CreateOrderAsync(
            userId, new[] { (productId, 2) }, "г. Москва, ул. Тестовая, 1", "+7 900 111-22-33");

        Assert.Equal(10_000m, order.Total);
        Assert.Equal(OrderStatus.New, order.Status);
        Assert.StartsWith("ORD-", order.Number);

        await using var db = factory.CreateDbContext();
        var product = await db.Products.SingleAsync(p => p.Id == productId);
        Assert.Equal(8, product.Stock);
    }

    [Fact]
    public async Task CreateOrder_EmptyCart_Throws()
    {
        using var factory = new TestDbFactory();
        var (userId, _) = await PrepareAsync(factory);
        var service = new OrderService(factory);

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CreateOrderAsync(userId, Array.Empty<(int, int)>(), "Адрес доставки", "1234567"));
    }

    [Fact]
    public async Task CreateOrder_NotEnoughStock_ThrowsAndKeepsStock()
    {
        using var factory = new TestDbFactory();
        var (userId, productId) = await PrepareAsync(factory);
        var service = new OrderService(factory);

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CreateOrderAsync(userId, new[] { (productId, 50) }, "г. Москва, ул. Тестовая, 1", "1234567"));

        await using var db = factory.CreateDbContext();
        var product = await db.Products.SingleAsync(p => p.Id == productId);
        Assert.Equal(10, product.Stock);
    }

    [Fact]
    public async Task CancelOrder_ReturnsStockBack()
    {
        using var factory = new TestDbFactory();
        var (userId, productId) = await PrepareAsync(factory);
        var service = new OrderService(factory);

        var order = await service.CreateOrderAsync(
            userId, new[] { (productId, 3) }, "г. Москва, ул. Тестовая, 1", "1234567");

        await service.UpdateStatusAsync(order.Id, OrderStatus.Cancelled);

        await using var db = factory.CreateDbContext();
        var product = await db.Products.SingleAsync(p => p.Id == productId);
        Assert.Equal(10, product.Stock);
    }

    [Fact]
    public async Task GetUserOrders_ReturnsOnlyOwnOrders()
    {
        using var factory = new TestDbFactory();
        var (userId, productId) = await PrepareAsync(factory);
        var service = new OrderService(factory);

        await service.CreateOrderAsync(
            userId, new[] { (productId, 1) }, "г. Москва, ул. Тестовая, 1", "1234567");

        var orders = await service.GetUserOrdersAsync(userId);

        Assert.Single(orders);
        Assert.Single(orders[0].Items);
    }
}
