using System.Collections.ObjectModel;
using System.Windows.Input;
using ElectronicsStore.App.Infrastructure;
using ElectronicsStore.Core.Models;
using ElectronicsStore.Core.Services;

namespace ElectronicsStore.App.ViewModels;

/// <summary>Модель представления списка заказов покупателя.</summary>
public class OrdersViewModel : ViewModelBase, IRefreshable
{
    private readonly OrderService _orderService;
    private readonly CurrentUserService _currentUser;

    public OrdersViewModel(OrderService orderService, CurrentUserService currentUser)
    {
        _orderService = orderService;
        _currentUser = currentUser;
        RefreshCommand = new AsyncRelayCommand(() => RefreshAsync(), () => !IsBusy);
    }

    public ObservableCollection<Order> Orders { get; } = new();

    public bool IsEmpty => Orders.Count == 0 && !IsBusy;

    public ICommand RefreshCommand { get; }

    public async Task RefreshAsync()
    {
        await RunAsync(async () =>
        {
            var orders = _currentUser.User is { } user
                ? await _orderService.GetUserOrdersAsync(user.Id)
                : new List<Order>();

            Orders.Clear();
            foreach (var order in orders)
                Orders.Add(order);

            OnPropertyChanged(nameof(IsEmpty));
        });
    }
}
