namespace ElectronicsStore.Core.Models;

/// <summary>Категория товаров (смартфоны, ноутбуки и т.д.).</summary>
public class Category
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public List<Product> Products { get; set; } = new();
}
