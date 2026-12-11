using ElectronicsStore.Core.Models;

namespace ElectronicsStore.Core.Services;

/// <summary>Позиция корзины: товар и выбранное количество.</summary>
public class CartItem
{
    public CartItem(Product product, int quantity)
    {
        Product = product;
        Quantity = quantity;
    }

    public Product Product { get; }

    public int Quantity { get; internal set; }

    public decimal Sum => Product.Price * Quantity;
}

/// <summary>
/// Корзина покупателя. Живёт в памяти в течение сеанса работы приложения
/// и оповещает представление об изменениях через событие <see cref="Changed"/>.
/// </summary>
public class CartService
{
    private readonly List<CartItem> _items = new();

    public event EventHandler? Changed;

    public IReadOnlyList<CartItem> Items => _items;

    public int PositionsCount => _items.Count;

    public int ProductsCount => _items.Sum(i => i.Quantity);

    public decimal Total => _items.Sum(i => i.Sum);

    public bool IsEmpty => _items.Count == 0;

    /// <summary>Добавляет товар в корзину с учётом остатка на складе.</summary>
    public void Add(Product product, int quantity = 1)
    {
        ArgumentNullException.ThrowIfNull(product);
        if (quantity <= 0)
            throw new Common.DomainException("Количество должно быть положительным.");
        if (!product.IsActive)
            throw new Common.DomainException("Товар недоступен для заказа.");
        if (product.Stock <= 0)
            throw new Common.DomainException("Товар отсутствует на складе.");

        var existing = _items.FirstOrDefault(i => i.Product.Id == product.Id);
        var inCart = existing?.Quantity ?? 0;
        if (inCart + quantity > product.Stock)
            throw new Common.DomainException(
                $"На складе доступно только {product.Stock} шт. товара «{product.Name}».");

        if (existing is null)
        {
            _items.Add(new CartItem(product, quantity));
        }
        else
        {
            existing.Quantity += quantity;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Increase(int productId)
    {
        var item = _items.FirstOrDefault(i => i.Product.Id == productId);
        if (item is null)
            return;

        if (item.Quantity + 1 > item.Product.Stock)
            throw new Common.DomainException(
                $"Достигнут предел остатка на складе ({item.Product.Stock} шт.).");

        item.Quantity++;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Decrease(int productId)
    {
        var item = _items.FirstOrDefault(i => i.Product.Id == productId);
        if (item is null)
            return;

        item.Quantity--;
        if (item.Quantity <= 0)
            _items.Remove(item);

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Remove(int productId)
    {
        var item = _items.FirstOrDefault(i => i.Product.Id == productId);
        if (item is null)
            return;

        _items.Remove(item);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        _items.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
