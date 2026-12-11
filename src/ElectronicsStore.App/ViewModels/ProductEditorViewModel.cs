using System.Collections.ObjectModel;
using System.Windows.Input;
using ElectronicsStore.App.Infrastructure;
using ElectronicsStore.Core.Models;
using ElectronicsStore.Core.Services;

namespace ElectronicsStore.App.ViewModels;

/// <summary>Модель представления диалога создания и редактирования товара.</summary>
public class ProductEditorViewModel : ViewModelBase
{
    private readonly CatalogAdminService _adminService;
    private readonly int _productId;
    private string _name = string.Empty;
    private string _brand = string.Empty;
    private string _model = string.Empty;
    private string _description = string.Empty;
    private decimal _price;
    private int _stock;
    private bool _isActive = true;
    private Category? _selectedCategory;

    public ProductEditorViewModel(
        CatalogAdminService adminService,
        IReadOnlyList<Category> categories,
        Product? product = null)
    {
        _adminService = adminService;

        Categories = new ObservableCollection<Category>(categories);
        _selectedCategory = Categories.FirstOrDefault();

        if (product is not null)
        {
            _productId = product.Id;
            _name = product.Name;
            _brand = product.Brand;
            _model = product.Model;
            _description = product.Description;
            _price = product.Price;
            _stock = product.Stock;
            _isActive = product.IsActive;
            _selectedCategory = Categories.FirstOrDefault(c => c.Id == product.CategoryId) ?? _selectedCategory;
        }

        SaveCommand = new AsyncRelayCommand(SaveAsync, () => !IsBusy);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(false));
    }

    public event Action<bool>? CloseRequested;

    public ObservableCollection<Category> Categories { get; }

    public string Title => _productId == 0 ? "Новый товар" : "Редактирование товара";

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string Brand
    {
        get => _brand;
        set => SetProperty(ref _brand, value);
    }

    public string Model
    {
        get => _model;
        set => SetProperty(ref _model, value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    public decimal Price
    {
        get => _price;
        set => SetProperty(ref _price, value);
    }

    public int Stock
    {
        get => _stock;
        set => SetProperty(ref _stock, value);
    }

    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    public Category? SelectedCategory
    {
        get => _selectedCategory;
        set => SetProperty(ref _selectedCategory, value);
    }

    public ICommand SaveCommand { get; }

    public ICommand CancelCommand { get; }

    private async Task SaveAsync()
    {
        await RunAsync(async () =>
        {
            if (SelectedCategory is null)
            {
                ErrorMessage = "Выберите категорию товара.";
                return;
            }

            var product = new Product
            {
                Id = _productId,
                Name = Name,
                Brand = Brand,
                Model = Model,
                Description = Description,
                Price = Price,
                Stock = Stock,
                IsActive = IsActive,
                CategoryId = SelectedCategory.Id
            };

            await _adminService.SaveProductAsync(product);
            CloseRequested?.Invoke(true);
        });
    }
}
