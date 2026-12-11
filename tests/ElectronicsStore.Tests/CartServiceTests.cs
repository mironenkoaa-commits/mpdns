using ElectronicsStore.Core.Common;
using ElectronicsStore.Core.Models;
using ElectronicsStore.Core.Services;
using Xunit;

namespace ElectronicsStore.Tests;

public class CartServiceTests
{
    private static Product CreateProduct(int id = 1, decimal price = 1000m, int stock = 5) => new()
    {
        Id = id,
        Name = $"Товар {id}",
        Price = price,
        Stock = stock,
        IsActive = true
    };

    [Fact]
    public void Add_NewProduct_CreatesLine()
    {
        var cart = new CartService();
        var product = CreateProduct();

        cart.Add(product, 2);

        Assert.Single(cart.Items);
        Assert.Equal(2, cart.ProductsCount);
        Assert.Equal(2000m, cart.Total);
    }

    [Fact]
    public void Add_SameProductTwice_IncreasesQuantity()
    {
        var cart = new CartService();
        var product = CreateProduct();

        cart.Add(product);
        cart.Add(product, 2);

        Assert.Single(cart.Items);
        Assert.Equal(3, cart.Items[0].Quantity);
        Assert.Equal(3000m, cart.Total);
    }

    [Fact]
    public void Add_MoreThanStock_ThrowsDomainException()
    {
        var cart = new CartService();

        Assert.Throws<DomainException>(() => cart.Add(CreateProduct(stock: 1), 2));
    }

    [Fact]
    public void Decrease_LastUnit_RemovesLine()
    {
        var cart = new CartService();
        cart.Add(CreateProduct(), 1);

        cart.Decrease(1);

        Assert.True(cart.IsEmpty);
        Assert.Equal(0m, cart.Total);
    }

    [Fact]
    public void Remove_DeletesLine()
    {
        var cart = new CartService();
        cart.Add(CreateProduct(1));
        cart.Add(CreateProduct(2));

        cart.Remove(1);

        Assert.Single(cart.Items);
        Assert.Equal(2, cart.Items[0].Product.Id);
    }

    [Fact]
    public void Changed_EventIsRaised_OnEveryModification()
    {
        var cart = new CartService();
        var raised = 0;
        cart.Changed += (_, _) => raised++;

        cart.Add(CreateProduct());
        cart.Increase(1);
        cart.Remove(1);

        Assert.Equal(3, raised);
    }
}
