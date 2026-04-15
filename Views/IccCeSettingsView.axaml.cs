using Avalonia.Controls;
using LanMountainDesktop.PluginSdk;
using IccCeLmdIntegration.ViewModels;

namespace IccCeLmdIntegration.Views;

public partial class IccCeSettingsView : SettingsPageBase
{
    private IccCeSettingsViewModel? _viewModel;

    public IccCeSettingsView()
    {
        InitializeComponent();

        DataContextChanged += OnDataContextChanged;
    }

    public override void OnNavigatedTo(object? parameter)
    {
        base.OnNavigatedTo(parameter);
        _viewModel = DataContext as IccCeSettingsViewModel;
    }

    private void OnDataContextChanged(object? sender, System.EventArgs e)
    {
        _viewModel = DataContext as IccCeSettingsViewModel;
    }

    private void OnSaveClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _viewModel?.SaveSettings();
    }

    private void OnResetClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _viewModel?.ResetToOriginal();
    }
}
