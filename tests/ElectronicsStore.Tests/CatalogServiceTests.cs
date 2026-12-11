using ElectronicsStore.Core.Models;
using ElectronicsStore.Core.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ElectronicsStore.Tests;

public class CatalogServiceTests
{
    private static async Task SeedAsync(TestDbFactory factory)
    {
        await using var db = factory.CreateDbContext();
        var phones = new Category { Name = "Смартфоны" };
        var laptops = new Category { Name = "Ноутбуки" };

        db.Products.AddRange(
            new Product { Name = "Смартфон Galaxy", Brand = "Samsung", Category = phones, Price = 50_000m, Stock = 5, IsActive = true },
            new Product { Name = "Смартфон iPhone", Brand = "Apple", Category = phones, Price = 90_000m, Stock = 3, IsActive = true },
            new Product { Name = "Ноутбук ThinkPad", Brand = "Lenovo", Category = laptops, Price = 70_000m, Stock = 2, IsActive = true },
            new Product { Name = "Снятый с продажи", Brand = "NoName", Category = laptops, Price = 100m, Stock = 0, IsActive = false });

        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task GetProducts_ReturnsOnlyActiveItems()
    {
        using var factory = new TestDbFactory();
        await SeedAsync(factory);
        var service = new CatalogService(factory);

        var products = await service.GetProductsAsync(new CatalogFilter());

        Assert.Equal(3, products.Count);
    }

    [Fact]
    public async Task GetProducts_SearchIsCaseInsensitiveForCyrillic()
    {
        using var factory = new TestDbFactory();
        await SeedAsync(factory);
        var service = new CatalogService(factory);

        var products = await service.GetProductsAsync(new CatalogFilter(SearchText: "смартфон"));

        Assert.Equal(2, products.Count);
    }

    [Fact]
    public async Task GetProducts_FiltersByCategory()
    {
        using var factory = new TestDbFactory();
        await SeedAsync(factory);
        var service = new CatalogService(factory);

        var categories = await service.GetCategoriesAsync();
        var phones = categories.Single(c => c.Name == "Смартфоны");
        var products = await service.GetProductsAsync(new CatalogFilter(CategoryId: phones.Id));

        Assert.Equal(2, products.Count);
        Assert.All(products, p => Assert.Equal("Смартфоны", p.CategoryName));
    }

    [Fact]
    public async Task GetProducts_SortsByPriceAscending()
    {
        using var factory = new TestDbFactory();
        await SeedAsync(factory);
        var service = new CatalogService(factory);

        var products = await service.GetProductsAsync(new CatalogFilter(Sort: ProductSort.PriceAsc));

        Assert.Equal(new[] { 50_000m, 70_000m, 90_000m }, products.Select(p => p.Price));
    }

    [Fact]
    public async Task DbInitializer_CreatesDemoCatalogAndUsers()
    {
        using var factory = new TestDbFactory(seed: true);

        await using var db = factory.CreateDbContext();
        Assert.True(await db.Users.CountAsync() >= 2);
        Assert.True(await db.Products.CountAsync() >= 10);
        Assert.True(await db.Categories.CountAsync() >= 5);
        Assert.True(await db.Orders.CountAsync() >= 1);
    }
}
