using System.Collections.ObjectModel;
using System.Windows.Input;
using ElectronicsStore.App.Infrastructure;
using ElectronicsStore.Core.Common;
using ElectronicsStore.Core.Models;
using ElectronicsStore.Core.Services;

namespace ElectronicsStore.App.ViewModels;

/// <summary>Вариант статуса для выпадающего списка администратора.</summary>
public record OrderStatusOption(string Name, OrderStatus Status)
{
    public override string ToString() => Name;
}

/// <summary>Модель представления административного раздела «Заказы».</summary>
public class AdminOrdersViewModel : ViewModelBase, IRefreshable
{
    private readonly OrderService _orderService;
    private readonly IDialogService _dialogService;
    private Order? _selectedOrder;
    private OrderStatusOption? _selectedStatus;
    private string? _statusMessage;

    public AdminOrdersViewModel(OrderService orderService, IDialogService dialogService)
    {
        _orderService = orderService;
        _dialogService = dialogService;

        Statuses = new[]
        {
            new OrderStatusOption("Новый", OrderStatus.New),
            new OrderStatusOption("Оплачен", OrderStatus.Paid),
            new OrderStatusOption("Отправлен", OrderStatus.Shipped),
            new OrderStatusOption("Выполнен", OrderStatus.Completed),
            new OrderStatusOption("Отменён", OrderStatus.Cancelled)
        };

        RefreshCommand = new AsyncRelayCommand(() => RefreshAsync(), () => !IsBusy);
        ApplyStatusCommand = new AsyncRelayCommand(ApplyStatusAsync,
            () => SelectedOrder is not null && SelectedStatus is not null && !IsBusy);
    }

    public ObservableCollection<Order> Orders { get; } = new();

    public IReadOnlyList<OrderStatusOption> Statuses { get; }

    public Order? SelectedOrder
    {
        get => _selectedOrder;
        set
        {
            if (!SetProperty(ref _selectedOrder, value))
                return;

            _selectedStatus = value is null
                ? null
                : Statuses.FirstOrDefault(s => s.Status == value.Status);
            OnPropertyChanged(nameof(SelectedStatus));
            OnPropertyChanged(nameof(HasSelectedOrder));
            OnPropertyChanged(nameof(SelectedOrderTotalText));
            ((AsyncRelayCommand)ApplyStatusCommand).RaiseCanExecuteChanged();
        }
    }

    public bool HasSelectedOrder => SelectedOrder is not null;

    public string SelectedOrderTotalText => SelectedOrder is null ? string.Empty : $"{SelectedOrder.Total:N0} ₽";

    public OrderStatusOption? SelectedStatus
    {
        get => _selectedStatus;
        set
        {
            if (SetProperty(ref _selectedStatus, value))
                ((AsyncRelayCommand)ApplyStatusCommand).RaiseCanExecuteChanged();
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

    public bool IsEmpty => Orders.Count == 0 && !IsBusy;

    public ICommand RefreshCommand { get; }

    public ICommand ApplyStatusCommand { get; }

    public async Task RefreshAsync()
    {
        await RunAsync(async () =>
        {
            var selectedId = SelectedOrder?.Id ?? 0;
            var orders = await _orderService.GetAllOrdersAsync();

            Orders.Clear();
            foreach (var order in orders)
                Orders.Add(order);

            _selectedOrder = Orders.FirstOrDefault(o => o.Id == selectedId);
            OnPropertyChanged(nameof(SelectedOrder));
            OnPropertyChanged(nameof(HasSelectedOrder));
            OnPropertyChanged(nameof(SelectedOrderTotalText));
            OnPropertyChanged(nameof(IsEmpty));
            ((AsyncRelayCommand)ApplyStatusCommand).RaiseCanExecuteChanged();
        });
    }

    private async Task ApplyStatusAsync()
    {
        if (SelectedOrder is null || SelectedStatus is null)
            return;

        try
        {
            await _orderService.UpdateStatusAsync(SelectedOrder.Id, SelectedStatus.Status);
            StatusMessage = $"Статус заказа {SelectedOrder.Number} изменён на «{SelectedStatus.Name}»";
            await RefreshAsync();
        }
        catch (DomainException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
    }
}
