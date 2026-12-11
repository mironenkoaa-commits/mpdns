using System.Globalization;
using System.IO;
using System.Windows;
using ElectronicsStore.App.Infrastructure;
using ElectronicsStore.App.ViewModels;
using ElectronicsStore.App.Views;
using ElectronicsStore.Core.Data;
using ElectronicsStore.Core.Security;
using ElectronicsStore.Core.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ElectronicsStore.App;

/// <summary>
/// Точка входа приложения: настройка контейнера зависимостей, инициализация
/// базы данных и переход между окном входа и главным окном.
/// </summary>
public partial class App : Application
{
    private MainWindow? _mainWindow;

    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var culture = new CultureInfo("ru-RU");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        Services = ConfigureServices();

        try
        {
            var factory = Services.GetRequiredService<IDbContextFactory<AppDbContext>>();
            using var db = factory.CreateDbContext();
            DbInitializer
                .InitializeAsync(db, Services.GetRequiredService<IPasswordHasher>())
                .GetAwaiter()
                .GetResult();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось инициализировать базу данных:\n{ex.Message}",
                "Ошибка запуска",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.Message, "Необработанная ошибка",
                MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        ShowLoginWindow();
    }

    private static ServiceProvider ConfigureServices()
    {
        var dataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
        Directory.CreateDirectory(dataDirectory);
        var databasePath = Path.Combine(dataDirectory, "shop.db");

        var services = new ServiceCollection();

        services.AddDbContextFactory<AppDbContext>(options =>
            options.UseSqlite($"Data Source={databasePath}"));

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<CartService>();
        services.AddSingleton<CurrentUserService>();
        services.AddSingleton<IDialogService, DialogService>();

        services.AddTransient<AuthService>();
        services.AddTransient<CatalogService>();
        services.AddTransient<OrderService>();
        services.AddTransient<CatalogAdminService>();
        services.AddTransient<StatisticsService>();

        services.AddTransient<LoginViewModel>();
        services.AddTransient<MainViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<CatalogViewModel>();
        services.AddTransient<CartViewModel>();
        services.AddTransient<OrdersViewModel>();
        services.AddTransient<AdminProductsViewModel>();
        services.AddTransient<AdminCategoriesViewModel>();
        services.AddTransient<AdminOrdersViewModel>();
        services.AddTransient<ProductEditorViewModel>();

        return services.BuildServiceProvider();
    }

    private void ShowLoginWindow()
    {
        var viewModel = Services.GetRequiredService<LoginViewModel>();
        var window = new LoginWindow { DataContext = viewModel };

        viewModel.LoginSucceeded += user =>
        {
            Services.GetRequiredService<CurrentUserService>().SignIn(user);

            try
            {
                ShowMainWindow();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
                return;
            }

            window.Close();
        };

        MainWindow = window;
        window.Show();
    }

    private void ShowMainWindow()
    {
        var viewModel = Services.GetRequiredService<MainViewModel>();
        _mainWindow = new MainWindow { DataContext = viewModel };

        viewModel.LogoutRequested += () =>
        {
            Services.GetRequiredService<CurrentUserService>().SignOut();
            Services.GetRequiredService<CartService>().Clear();

            _mainWindow.Close();
            _mainWindow = null;
            ShowLoginWindow();
        };

        _mainWindow.Closed += (_, _) =>
        {
            if (_mainWindow is null)
                return;

            if (Services.GetRequiredService<CurrentUserService>().IsAuthenticated)
                Shutdown();
        };

        MainWindow = _mainWindow;
        _mainWindow.Show();
    }
}
