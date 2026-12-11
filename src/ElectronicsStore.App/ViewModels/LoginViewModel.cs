using System.Collections.ObjectModel;
using System.Windows.Input;
using ElectronicsStore.App.Infrastructure;
using ElectronicsStore.Core.Models;
using ElectronicsStore.Core.Services;

namespace ElectronicsStore.App.ViewModels;

/// <summary>Модель представления экрана входа и регистрации.</summary>
public class LoginViewModel : ViewModelBase
{
    private readonly AuthService _authService;
    private bool _isRegisterMode;
    private string _login = string.Empty;
    private string _password = string.Empty;
    private string _fullName = string.Empty;
    private string _email = string.Empty;
    private string _phone = string.Empty;

    public LoginViewModel(AuthService authService)
    {
        _authService = authService;
        LoginCommand = new AsyncRelayCommand(LoginAsync, () => !IsBusy);
        RegisterCommand = new AsyncRelayCommand(RegisterAsync, () => !IsBusy);
        ToggleModeCommand = new RelayCommand(ToggleMode);
    }

    public event Action<User>? LoginSucceeded;

    public bool IsRegisterMode
    {
        get => _isRegisterMode;
        private set
        {
            if (SetProperty(ref _isRegisterMode, value))
            {
                ErrorMessage = null;
                OnPropertyChanged(nameof(ModeTitle));
                OnPropertyChanged(nameof(SubmitText));
                OnPropertyChanged(nameof(ModeSwitchText));
            }
        }
    }

    public string ModeTitle => IsRegisterMode ? "Регистрация покупателя" : "Вход в магазин";

    public string SubmitText => IsRegisterMode ? "Зарегистрироваться" : "Войти";

    public string ModeSwitchText => IsRegisterMode
        ? "Уже есть учётная запись? Войти"
        : "Нет учётной записи? Зарегистрироваться";

    public string Login
    {
        get => _login;
        set => SetProperty(ref _login, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public string FullName
    {
        get => _fullName;
        set => SetProperty(ref _fullName, value);
    }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string Phone
    {
        get => _phone;
        set => SetProperty(ref _phone, value);
    }

    public ICommand LoginCommand { get; }

    public ICommand RegisterCommand { get; }

    public ICommand ToggleModeCommand { get; }

    private Task LoginAsync() => RunAsync(async () =>
    {
        var user = await _authService.LoginAsync(Login, Password);
        LoginSucceeded?.Invoke(user);
    });

    private Task RegisterAsync() => RunAsync(async () =>
    {
        var user = await _authService.RegisterAsync(Login, Password, FullName, Email, Phone);
        LoginSucceeded?.Invoke(user);
    });

    private void ToggleMode()
    {
        IsRegisterMode = !IsRegisterMode;
    }
}
