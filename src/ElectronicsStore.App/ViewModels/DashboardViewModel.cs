using System.Collections.ObjectModel;
using System.Windows.Input;
using ElectronicsStore.App.Infrastructure;
using ElectronicsStore.Core.Services;

namespace ElectronicsStore.App.ViewModels;

/// <summary>Модель представления сводки администратора.</summary>
public class DashboardViewModel : ViewModelBase, IRefreshable
{
    private readonly StatisticsService _statisticsService;
    private int _productsCount;
    private int _ordersCount;
    private int _newOrdersCount;
    private decimal _revenue;

    public DashboardViewModel(StatisticsService statisticsService)
    {
        _statisticsService = statisticsService;
        RefreshCommand = new AsyncRelayCommand(() => RefreshAsync(), () => !IsBusy);
    }

    public ObservableCollection<TopProduct> TopProducts { get; } = new();

    public int ProductsCount
    {
        get => _productsCount;
        private set => SetProperty(ref _productsCount, value);
    }

    public int OrdersCount
    {
        get => _ordersCount;
        private set => SetProperty(ref _ordersCount, value);
    }

    public int NewOrdersCount
    {
        get => _newOrdersCount;
        private set => SetProperty(ref _newOrdersCount, value);
    }

    public decimal Revenue
    {
        get => _revenue;
        private set
        {
            if (SetProperty(ref _revenue, value))
                OnPropertyChanged(nameof(RevenueText));
        }
    }

    public string RevenueText => $"{Revenue:N0} ₽";

    public bool HasTopProducts => TopProducts.Count > 0;

    public ICommand RefreshCommand { get; }

    public async Task RefreshAsync()
    {
        await RunAsync(async () =>
        {
            var summary = await _statisticsService.GetSummaryAsync();

            ProductsCount = summary.ProductsCount;
            OrdersCount = summary.OrdersCount;
            NewOrdersCount = summary.NewOrdersCount;
            Revenue = summary.Revenue;

            TopProducts.Clear();
            foreach (var item in summary.TopProducts)
                TopProducts.Add(item);

            OnPropertyChanged(nameof(HasTopProducts));
        });
    }
}
