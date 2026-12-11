using System.Windows;
using ElectronicsStore.App.ViewModels;

namespace ElectronicsStore.App.Views;

public partial class ProductEditorWindow : Window
{
    private ProductEditorViewModel? _viewModel;

    public ProductEditorWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_viewModel is not null)
            _viewModel.CloseRequested -= OnCloseRequested;

        _viewModel = e.NewValue as ProductEditorViewModel;

        if (_viewModel is not null)
            _viewModel.CloseRequested += OnCloseRequested;
    }

    private void OnCloseRequested(bool result)
    {
        DialogResult = result;
    }
}
