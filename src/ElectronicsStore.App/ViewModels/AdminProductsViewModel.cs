using System.Collections.ObjectModel;
using System.Windows.Input;
using ElectronicsStore.App.Infrastructure;
using ElectronicsStore.Core.Common;
using ElectronicsStore.Core.Models;
using ElectronicsStore.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ElectronicsStore.App.ViewModels;

/// <summary>Модель представления административного раздела «Товары».</summary>
public class AdminProductsViewModel : ViewModelBase, IRefreshable
{
    private readonly CatalogAdminService _adminService;
    private readonly IServiceProvider _services;
    private readonly IDialogService _dialogService;
    private string _searchText = string.Empty;
    private Product? _selectedProduct;
    private string? _statusMessage;

    public AdminProductsViewModel(
        CatalogAdminService adminService,
        IServiceProvider services,
        IDialogService dialogService)
    {
        _adminService = adminService;
        _services = services;
        _dialogService = dialogService;

        RefreshCommand = new AsyncRelayCommand(() => RefreshAsync(), () => !IsBusy);
        SearchCommand = new AsyncRelayCommand(() => RefreshAsync(), () => !IsBusy);
        AddCommand = new AsyncRelayCommand(AddAsync, () => !IsBusy);
        EditCommand = new AsyncRelayCommand(EditAsync, () => SelectedProduct is not null && !IsBusy);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync, () => SelectedProduct is not null && !IsBusy);
    }

    public ObservableCollection<Product> Products { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public Product? SelectedProduct
    {
        get => _selectedProduct;
        set
        {
            if (SetProperty(ref _selectedProduct, value))
            {
                ((AsyncRelayCommand)EditCommand).RaiseCanExecuteChanged();
                ((AsyncRelayCommand)DeleteCommand).RaiseCanExecuteChanged();
            }
        }
    }

    public string? StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(HasStatusMessage));
        }
    }

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public bool IsEmpty => Products.Count == 0 && !IsBusy;

    public ICommand RefreshCommand { get; }

    public ICommand SearchCommand { get; }

    public ICommand AddCommand { get; }

    public ICommand EditCommand { get; }

    public ICommand DeleteCommand { get; }

    public async Task RefreshAsync()
    {
        await RunAsync(async () =>
        {
            var products = await _adminService.GetAllProductsAsync(SearchText);
            Products.Clear();
            foreach (var product in products)
                Products.Add(product);

            OnPropertyChanged(nameof(IsEmpty));
        });
    }

    private async Task AddAsync()
    {
        var categories = await _adminService.GetAllCategoriesAsync();
        if (categories.Count == 0)
        {
            _dialogService.ShowError("Сначала создайте хотя бы одну категорию товаров.");
            return;
        }

        var editor = ActivatorUtilities.CreateInstance<ProductEditorViewModel>(_services, categories, null);
        if (_dialogService.ShowProductEditor(editor))
        {
            StatusMessage = "Товар добавлен в каталог";
            await RefreshAsync();
        }
    }

    private async Task EditAsync()
    {
        if (SelectedProduct is null)
            return;

        var categories = await _adminService.GetAllCategoriesAsync();
        var copy = new Product
        {
            Id = SelectedProduct.Id,
            Name = SelectedProduct.Name,
            Brand = SelectedProduct.Brand,
            Model = SelectedProduct.Model,
            Description = SelectedProduct.Description,
            Price = SelectedProduct.Price,
            Stock = SelectedProduct.Stock,
            IsActive = SelectedProduct.IsActive,
            CategoryId = SelectedProduct.CategoryId
        };

        var editor = ActivatorUtilities.CreateInstance<ProductEditorViewModel>(_services, categories, copy);
        if (_dialogService.ShowProductEditor(editor))
        {
            StatusMessage = "Изменения сохранены";
            await RefreshAsync();
        }
    }

    private async Task DeleteAsync()
    {
        if (SelectedProduct is null)
            return;

        if (!_dialogService.Confirm($"Удалить товар «{SelectedProduct.Name}»?", "Удаление товара"))
            return;

        try
        {
            await _adminService.DeleteProductAsync(SelectedProduct.Id);
            StatusMessage = "Товар удалён";
            await RefreshAsync();
        }
        catch (DomainException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
    }
}
