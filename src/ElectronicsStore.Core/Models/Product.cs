using System.ComponentModel.DataAnnotations.Schema;

namespace ElectronicsStore.Core.Models;

/// <summary>Товар каталога интернет-магазина электроники.</summary>
public class Product
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Brand { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>Цена в рублях.</summary>
    public decimal Price { get; set; }

    /// <summary>Остаток на складе, шт.</summary>
    public int Stock { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<OrderItem> OrderItems { get; set; } = new();

    /// <summary>Есть ли товар в наличии.</summary>
    [NotMapped]
    public bool InStock => Stock > 0;

    /// <summary>Подпись остатка для витрины.</summary>
    [NotMapped]
    public string StockText => Stock > 0 ? $"В наличии: {Stock} шт." : "Нет в наличии";

    /// <summary>Полное наименование с брендом.</summary>
    [NotMapped]
    public string Title => string.IsNullOrWhiteSpace(Brand) ? Name : $"{Brand} {Name}";

    [NotMapped]
    public string CategoryName => Category?.Name ?? string.Empty;
}
