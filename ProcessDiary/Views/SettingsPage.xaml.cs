using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ProcessDiary.Domain.Abstractions;
using ProcessDiary.ViewModels;

namespace ProcessDiary.Views;

/// <summary>Edits settings and offers the privacy actions.</summary>
public sealed partial class SettingsPage : Page
{
    /// <summary>Initializes the page.</summary>
    /// <param name="viewModel">The view model of the page.</param>
    /// <param name="packageIdentity">Identifies whether package identity is available.</param>
    public SettingsPage(SettingsViewModel viewModel, IPackageIdentityService packageIdentity)
    {
        ViewModel = viewModel;
        InitializeComponent();
        UpdatesSettingsPanel.Visibility = packageIdentity.IsPackaged
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    /// <summary>Gets the view model of the page.</summary>
    public SettingsViewModel ViewModel { get; }

    private void OnLoaded(object sender, RoutedEventArgs e) => ViewModel.Reload();
}
