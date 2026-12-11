using System.Collections.ObjectModel;
using System.Windows.Input;
using ElectronicsStore.App.Infrastructure;
using ElectronicsStore.Core.Models;
using ElectronicsStore.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ElectronicsStore.App.ViewModels;

/// <summary>Элемент бокового меню.</summary>
public class NavItem
{
    public NavItem(string key, string title, string icon)
    {
        Key = key;
        Title = title;
        Icon = icon;
    }

    public string Key { get; }

    public string Title { get; }

    public string Icon { get; }
}

/// <summary>Главная модель представления: меню, навигация, состояние текущего пользователя и корзины.</summary>
public class MainViewModel : ViewModelBase
{
    private readonly IServiceProvider _services;
    private readonly CurrentUserService _currentUser;
    private readonly CartService _cart;
    private readonly Dictionary<string, ViewModelBase> _cache = new();
    private NavItem? _selectedNav;
    private ViewModelBase? _currentViewModel;

    public MainViewModel(
        IServiceProvider services,
        CurrentUserService currentUser,
        CartService cart,
        IDialogService dialogService)
    {
        _services = services;
        _currentUser = currentUser;
        _cart = cart;
        User = currentUser.User ?? throw new InvalidOperationException("Пользователь не авторизован.");

        NavItems = new ObservableCollection<NavItem>();
        if (User.Role == UserRole.Admin)
        {
            NavItems.Add(new NavItem("dashboard", "Сводка", "\uE9D9"));
            NavItems.Add(new NavItem("adminProducts", "Товары", "\uE7B8"));
            NavItems.Add(new NavItem("adminCategories", "Категории", "\uE8EC"));
            NavItems.Add(new NavItem("adminOrders", "Заказы", "\uE7BF"));
            NavItems.Add(new NavItem("catalog", "Витрина", "\uE71D"));
        }
        else
        {
            NavItems.Add(new NavItem("catalog", "Каталог", "\uE7BF"));
            NavItems.Add(new NavItem("cart", "Корзина", "\uE7BF"));
            NavItems.Add(new NavItem("orders", "Мои заказы", "\uE8A5"));
        }

        LogoutCommand = new RelayCommand(Logout);
        GoToCartCommand = new RelayCommand(() => Select("cart"));

        _cart.Changed += (_, _) => NotifyCartChanged();
        _selectedNav = NavItems[0];
        Navigate(_selectedNav);
    }

    public event Action? LogoutRequested;

    public User User { get; }

    public string UserDisplayName => User.FullName;

    public string UserRoleText => User.Role == UserRole.Admin ? "Администратор" : "Покупатель";

    public string HeaderSubtitle => IsAdmin
        ? "Управление ассортиментом, заказами и покупателями"
        : "Поиск техники, корзина и оформление заказов";

    public string UserInitials
    {
        get
        {
            var parts = User.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 2
                ? $"{parts[0][0]}{parts[1][0]}"
                : (parts.Length == 1 ? parts[0][..1] : "?");
        }
    }

    public ObservableCollection<NavItem> NavItems { get; }

    public NavItem? SelectedNav
    {
        get => _selectedNav;
        set
        {
            if (SetProperty(ref _selectedNav, value) && value is not null)
                Navigate(value);
        }
    }

    public ViewModelBase? CurrentViewModel
    {
        get => _currentViewModel;
        private set => SetProperty(ref _currentViewModel, value);
    }

    public string CartCountText => _cart.ProductsCount == 0 ? "Корзина" : $"Корзина · {_cart.ProductsCount}";

    public string CartTotalText => $"{_cart.Total:N0} ₽";

    public bool HasCartItems => !_cart.IsEmpty;

    public bool IsAdmin => User.Role == UserRole.Admin;

    public ICommand LogoutCommand { get; }

    public ICommand GoToCartCommand { get; }

    public void Select(string key) => SelectedNav = NavItems.FirstOrDefault(n => n.Key == key);

    private void Navigate(NavItem item)
    {
        if (!_cache.TryGetValue(item.Key, out var vm))
        {
            vm = item.Key switch
            {
                "dashboard" => _services.GetRequiredService<DashboardViewModel>(),
                "catalog" => _services.GetRequiredService<CatalogViewModel>(),
                "cart" => _services.GetRequiredService<CartViewModel>(),
                "orders" => _services.GetRequiredService<OrdersViewModel>(),
                "adminProducts" => _services.GetRequiredService<AdminProductsViewModel>(),
                "adminCategories" => _services.GetRequiredService<AdminCategoriesViewModel>(),
                "adminOrders" => _services.GetRequiredService<AdminOrdersViewModel>(),
                _ => throw new ArgumentOutOfRangeException(nameof(item))
            };

            if (vm is CartViewModel cartVm)
                cartVm.OrderPlaced += () => Select("orders");

            _cache[item.Key] = vm;
        }

        CurrentViewModel = vm;

        if (vm is IRefreshable refreshable)
            _ = refreshable.RefreshAsync();
    }

    private void NotifyCartChanged()
    {
        OnPropertyChanged(nameof(CartCountText));
        OnPropertyChanged(nameof(CartTotalText));
        OnPropertyChanged(nameof(HasCartItems));
    }

    private void Logout()
    {
        LogoutRequested?.Invoke();
    }
}
