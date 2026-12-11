using System.Collections.ObjectModel;
using System.Windows.Input;
using ElectronicsStore.App.Infrastructure;
using ElectronicsStore.Core.Common;
using ElectronicsStore.Core.Models;
using ElectronicsStore.Core.Services;

namespace ElectronicsStore.App.ViewModels;

/// <summary>Модель представления административного раздела «Категории».</summary>
public class AdminCategoriesViewModel : ViewModelBase, IRefreshable
{
    private readonly CatalogAdminService _adminService;
    private readonly IDialogService _dialogService;
    private Category? _selectedCategory;
    private string _name = string.Empty;
    private string _description = string.Empty;
    private bool _isActive = true;
    private string? _statusMessage;

    public AdminCategoriesViewModel(CatalogAdminService adminService, IDialogService dialogService)
    {
        _adminService = adminService;
        _dialogService = dialogService;

        RefreshCommand = new AsyncRelayCommand(() => RefreshAsync(), () => !IsBusy);
        NewCommand = new RelayCommand(StartNew);
        SaveCommand = new AsyncRelayCommand(SaveAsync, () => !IsBusy);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync, () => SelectedCategory is not null && !IsBusy);
    }

    public ObservableCollection<Category> Categories { get; } = new();

    public Category? SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (!SetProperty(ref _selectedCategory, value))
                return;

            if (value is not null)
            {
                Name = value.Name;
                Description = value.Description;
                IsActive = value.IsActive;
            }

            OnPropertyChanged(nameof(EditorTitle));
            ((AsyncRelayCommand)DeleteCommand).RaiseCanExecuteChanged();
        }
    }

    public string EditorTitle => SelectedCategory is null ? "Новая категория" : "Редактирование категории";

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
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

    public bool IsEmpty => Categories.Count == 0 && !IsBusy;

    public ICommand RefreshCommand { get; }

    public ICommand NewCommand { get; }

    public ICommand SaveCommand { get; }

    public ICommand DeleteCommand { get; }

    public async Task RefreshAsync()
    {
        await RunAsync(async () =>
        {
            var selectedId = SelectedCategory?.Id ?? 0;
            var categories = await _adminService.GetAllCategoriesAsync();

            Categories.Clear();
            foreach (var category in categories)
                Categories.Add(category);

            _selectedCategory = Categories.FirstOrDefault(c => c.Id == selectedId);
            OnPropertyChanged(nameof(SelectedCategory));
            OnPropertyChanged(nameof(EditorTitle));
            OnPropertyChanged(nameof(IsEmpty));
            ((AsyncRelayCommand)DeleteCommand).RaiseCanExecuteChanged();
        });
    }

    private void StartNew()
    {
        SelectedCategory = null;
        Name = string.Empty;
        Description = string.Empty;
        IsActive = true;
        StatusMessage = null;
        ErrorMessage = null;
    }

    private async Task SaveAsync()
    {
        await RunAsync(async () =>
        {
            var category = new Category
            {
                Id = SelectedCategory?.Id ?? 0,
                Name = Name,
                Description = Description,
                IsActive = IsActive
            };

            var saved = await _adminService.SaveCategoryAsync(category);
            StatusMessage = SelectedCategory is null ? "Категория создана" : "Изменения сохранены";

            await RefreshAsync();
            _selectedCategory = Categories.FirstOrDefault(c => c.Id == saved.Id);
            OnPropertyChanged(nameof(SelectedCategory));
            OnPropertyChanged(nameof(EditorTitle));
        });
    }

    private async Task DeleteAsync()
    {
        if (SelectedCategory is null)
            return;

        if (!_dialogService.Confirm(
                $"Удалить категорию «{SelectedCategory.Name}»?",
                "Удаление категории"))
            return;

        try
        {
            await _adminService.DeleteCategoryAsync(SelectedCategory.Id);
            StatusMessage = "Категория удалена";
            StartNew();
            await RefreshAsync();
        }
        catch (DomainException ex)
        {
            _dialogService.ShowError(ex.Message);
        }
    }
}
