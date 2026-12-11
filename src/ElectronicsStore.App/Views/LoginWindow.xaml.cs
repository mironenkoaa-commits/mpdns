using System.Windows;
using ElectronicsStore.App.ViewModels;

namespace ElectronicsStore.App.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
    }

    // PasswordBox не поддерживает привязку Password, поэтому значение передаётся вручную.
    private void PasswordBox_OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is LoginViewModel viewModel)
            viewModel.Password = PasswordBox.Password;
    }
}
