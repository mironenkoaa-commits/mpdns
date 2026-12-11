using System.Windows;
using ElectronicsStore.App.Views;

namespace ElectronicsStore.App.Infrastructure;

/// <summary>Реализация сервиса диалогов на основе MessageBox и модальных окон WPF.</summary>
public class DialogService : IDialogService
{
    public void ShowInfo(string message, string title = "Электроника") =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public void ShowError(string message, string title = "Ошибка") =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);

    public bool Confirm(string message, string title = "Подтверждение") =>
        MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public bool ShowProductEditor(object editorViewModel)
    {
        var window = new ProductEditorWindow
        {
            DataContext = editorViewModel,
            Owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
        };

        return window.ShowDialog() == true;
    }
}
