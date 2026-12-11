using System.Collections.ObjectModel;
using System.Windows.Input;
using ElectronicsStore.App.Infrastructure;
using ElectronicsStore.Core.Models;
using ElectronicsStore.Core.Services;

namespace ElectronicsStore.App.ViewModels;

/// <summary>Строка корзины.</summary>
public class CartLineViewModel
{
    public CartLineViewModel(CartItem item, ICommand increase, ICommand decrease, ICommand remove)
    {
        Product = item.Product;
        Quantity = item.Quantity;
        Sum = item.Sum;
        IncreaseCommand = increase;
        DecreaseCommand = decrease;
        RemoveCommand = remove;
    }

    public Product Product { get; }

    public int Quantity { get; }

    public decimal Sum { get; }

    public ICommand IncreaseCommand { get; }

    public ICommand DecreaseCommand { get; }

    public ICommand RemoveCommand { get; }
}

/// <summary>Модель представления корзины и оформления заказа.</summary>
public class CartViewModel : ViewModelBase, IRefreshable
{
    private readonly CartService _cartService;
    private readonly OrderService _orderService;
    private readonly CurrentUserService _currentUser;
    private readonly IDialogService _dialogService;
    private string _deliveryAddress = string.Empty;
    private string _contactPhone = string.Empty;
    private string _comment = string.Empty;
    private bool _profileLoaded;

    public CartViewModel(
        CartService cartService,
        OrderService orderService,
        CurrentUserService currentUser,
        IDialogService dialogService)
    {
        _cartService = cartService;
        _orderService = orderService;
        _currentUser = currentUser;
        _dialogService = dialogService;

        IncreaseCommand = new RelayCommand(p => ChangeQuantity(p, 1));
        DecreaseCommand = new RelayCommand(p => ChangeQuantity(p, -1));
        RemoveCommand = new RelayCommand(RemoveLine);
        ClearCommand = new RelayCommand(ClearCart, () => !_cartService.IsEmpty);
        PlaceOrderCommand = new AsyncRelayCommand(PlaceOrderAsync, () => !_cartService.IsEmpty && !IsBusy);

        _cartService.Changed += (_, _) => ReloadLines();
    }

    public event Action? OrderPlaced;

    public ObservableCollection<CartLineViewModel> Lines { get; } = new();

    public string DeliveryAddress
    {
        get => _deliveryAddress;
        set => SetProperty(ref _deliveryAddress, value);
    }

    public string ContactPhone
    {
        get => _contactPhone;
        set => SetProperty(ref _contactPhone, value);
    }

    public string Comment
    {
        get => _comment;
        set => SetProperty(ref _comment, value);
    }

    public decimal Total => _cartService.Total;

    public int ProductsCount => _cartService.ProductsCount;

    public bool IsEmpty => _cartService.IsEmpty;

    public bool HasItems => !_cartService.IsEmpty;

    public ICommand IncreaseCommand { get; }

    public ICommand DecreaseCommand { get; }

    public ICommand RemoveCommand { get; }

    public ICommand ClearCommand { get; }

    public ICommand PlaceOrderCommand { get; }

    public Task RefreshAsync()
    {
        if (!_profileLoaded && _currentUser.User is { } user)
        {
            DeliveryAddress = user.Address;
            ContactPhone = user.Phone;
            _profileLoaded = true;
        }

        ReloadLines();
        return Task.CompletedTask;
    }

    private void ReloadLines()
    {
        Lines.Clear();
        foreach (var item in _cartService.Items)
        {
            var id = item.Product.Id;
            Lines.Add(new CartLineViewModel(
                item,
                new RelayCommand(_ => SafeCartAction(() => _cartService.Increase(id))),
                new RelayCommand(_ => SafeCartAction(() => _cartService.Decrease(id))),
                new RelayCommand(_ => SafeCartAction(() => _cartService.Remove(id)))));
        }

        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(ProductsCount));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasItems));
        ((RelayCommand)ClearCommand).RaiseCanExecuteChanged();
        ((AsyncRelayCommand)PlaceOrderCommand).RaiseCanExecuteChanged();
    }

    private void ChangeQuantity(object? parameter, int delta)
    {
        if (parameter is not CartLineViewModel line)
            return;

        SafeCartAction(() =>
        {
            if (delta > 0)
                _cartService.Increase(line.Product.Id);
            else
                _cartService.Decrease(line.Product.Id);
        });
    }

    private void RemoveLine(object? parameter)
    {
        if (parameter is CartLineViewModel line)
            SafeCartAction(() => _cartService.Remove(line.Product.Id));
    }

    private void ClearCart()
    {
        if (_dialogService.Confirm("Очистить корзину?", "Корзина"))
            _cartService.Clear();
    }

    private async Task PlaceOrderAsync()
    {
        if (_currentUser.User is not { } user)
            return;

        await RunAsync(async () =>
        {
            var items = _cartService.Items
                .Select(i => (i.Product.Id, i.Quantity))
                .ToList();

            if (!_dialogService.Confirm(
                    $"Оформить заказ на сумму {Total:N0} ₽?\nДоставка: {DeliveryAddress}",
                    "Подтверждение заказа"))
                return;

            var order = await _orderService.CreateOrderAsync(
                user.Id, items, DeliveryAddress, ContactPhone, Comment);

            _cartService.Clear();
            _comment = string.Empty;
            OnPropertyChanged(nameof(Comment));

            _dialogService.ShowInfo(
                $"Заказ {order.Number} успешно оформлен.\nСумма: {order.Total:N0} ₽\n" +
                "Отслеживать статус можно в разделе «Мои заказы».",
                "Заказ оформлен");

            OrderPlaced?.Invoke();
        });
    }

    private void SafeCartAction(Action action)
    {
        try
        {
            action();
        }
        catch (Core.Common.DomainException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
    }
}
