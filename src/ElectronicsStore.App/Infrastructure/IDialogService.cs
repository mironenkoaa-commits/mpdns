namespace ElectronicsStore.App.Infrastructure;

/// <summary>Сервис диалоговых окон. Изолирует модели представления от прямых вызовов MessageBox.</summary>
public interface IDialogService
{
    void ShowInfo(string message, string title = "Электроника");

    void ShowError(string message, string title = "Ошибка");

    bool Confirm(string message, string title = "Подтверждение");

    /// <summary>Открывает модальное окно редактирования товара. Возвращает true при сохранении.</summary>
    bool ShowProductEditor(object editorViewModel);
}
