using System.ComponentModel.DataAnnotations.Schema;

namespace ElectronicsStore.Core.Models;

/// <summary>Статус жизненного цикла заказа.</summary>
public enum OrderStatus
{
    New = 0,
    Paid = 1,
    Shipped = 2,
    Completed = 3,
    Cancelled = 4
}

/// <summary>Заказ покупателя.</summary>
public class Order
{
    public int Id { get; set; }

    /// <summary>Человекочитаемый номер заказа, например ORD-2026-000042.</summary>
    public string Number { get; set; } = string.Empty;

    public int UserId { get; set; }

    public User? User { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public OrderStatus Status { get; set; } = OrderStatus.New;

    public decimal Total { get; set; }

    public string DeliveryAddress { get; set; } = string.Empty;

    public string ContactPhone { get; set; } = string.Empty;

    public string Comment { get; set; } = string.Empty;

    public List<OrderItem> Items { get; set; } = new();

    public int TotalQuantity => Items.Sum(i => i.Quantity);

    /// <summary>Название статуса для отображения в интерфейсе.</summary>
    [NotMapped]
    public string StatusText => Status.ToRussian();
}

/// <summary>Позиция заказа. Хранит снимок названия и цены на момент покупки.</summary>
public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public Order? Order { get; set; }

    public int ProductId { get; set; }

    public Product? Product { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    public decimal Sum => UnitPrice * Quantity;
}
