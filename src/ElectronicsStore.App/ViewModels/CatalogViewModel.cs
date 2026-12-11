using System.Collections.ObjectModel;
using System.Windows.Input;
using ElectronicsStore.App.Infrastructure;
using ElectronicsStore.Core.Common;
using ElectronicsStore.Core.Models;
using ElectronicsStore.Core.Services;

namespace ElectronicsStore.App.ViewModels;

/// <summary>Вариант сортировки для выпадающего списка.</summary>
public record SortOption(string Title, ProductSort Sort);

/// <summary>Модель представления каталога: поиск, фильтрация, сортировка и добавление в корзину.</summary>
public class CatalogViewModel : ViewModelBase, IRefreshable
{
    private readonly CatalogService _catalogService;
    private readonly CartService _cartService;
    private readonly IDialogService _dialogService;
    private string _searchText = string.Empty;
    private Category? _selectedCategory;
    private SortOption _selectedSort;
    private string? _statusMessage;

    public CatalogViewModel(CatalogService catalogService, CartService cartService, IDialogService dialogService)
    {
        _catalogService = catalogService;
        _cartService = cartService;
        _dialogService = dialogService;
        _selectedSort = SortOptions[0];

        SearchCommand = new RelayCommand(() => _ = RefreshAsync());
        ResetCommand = new RelayCommand(Reset);
        AddToCartCommand = new RelayCommand(AddToCart);
        ClearStatusCommand = new RelayCommand(() => StatusMessage = null);
    }

    public ObservableCollection<Product> Products { get; } = new();

    public ObservableCollection<Category> Categories { get; } = new();

    public static IReadOnlyList<SortOption> SortOptions { get; } = new[]
    {
        new SortOption("По названию", ProductSort.NameAsc),
        new SortOption("Сначала дешёвые", ProductSort.PriceAsc),
        new SortOption("Сначала дорогие", ProductSort.PriceDesc),
        new SortOption("Сначала новые", ProductSort.Newest)
    };

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public Category? SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetProperty(ref _selectedCategory, value))
                _ = RefreshAsync();
        }
    }

    public SortOption SelectedSort
    {
        get => _selectedSort;
        set
        {
            if (SetProperty(ref _selectedSort, value) && value is not null)
                _ = RefreshAsync();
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

    public ICommand SearchCommand { get; }

    public ICommand ResetCommand { get; }

    public ICommand AddToCartCommand { get; }

    public ICommand ClearStatusCommand { get; }

    public async Task RefreshAsync()
    {
        await RunAsync(async () =>
        {
            var categories = await _catalogService.GetCategoriesAsync();
            var previouslySelected = SelectedCategory?.Id ?? 0;

            Categories.Clear();
            Categories.Add(new Category { Id = 0, Name = "Все категории" });
            foreach (var category in categories)
                Categories.Add(category);

            _selectedCategory = Categories.FirstOrDefault(c => c.Id == previouslySelected) ?? Categories[0];
            OnPropertyChanged(nameof(SelectedCategory));

            var products = await _catalogService.GetProductsAsync(new CatalogFilter(
                SearchText,
                SelectedCategory?.Id is > 0 ? SelectedCategory.Id : null,
                SelectedSort?.Sort ?? ProductSort.NameAsc));

            Products.Clear();
            foreach (var product in products)
                Products.Add(product);

            OnPropertyChanged(nameof(IsEmpty));
        });
    }

    private void Reset()
    {
        _searchText = string.Empty;
        OnPropertyChanged(nameof(SearchText));
        _selectedCategory = Categories.FirstOrDefault();
        OnPropertyChanged(nameof(SelectedCategory));
        _selectedSort = SortOptions[0];
        OnPropertyChanged(nameof(SelectedSort));
        StatusMessage = null;
        _ = RefreshAsync();
    }

    private void AddToCart(object? parameter)
    {
        if (parameter is not Product product)
            return;

        try
        {
            _cartService.Add(product);
            StatusMessage = $"«{product.Name}» добавлен в корзину";
        }
        catch (DomainException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
    }
}
