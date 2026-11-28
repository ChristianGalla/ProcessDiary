using Microsoft.UI.Xaml.Controls;

namespace ProcessDiary.Services;

/// <summary>Shows dialogs in the main window.</summary>
public sealed class DialogService : IDialogService
{
    private readonly IShellWindowService _shell;
    private readonly ILocalizedStrings _strings;

    /// <summary>Initializes the service.</summary>
    /// <param name="shell">Provides the XAML root of the main window.</param>
    /// <param name="strings">Resolves localized standard dialog buttons.</param>
    public DialogService(IShellWindowService shell, ILocalizedStrings strings)
    {
        _shell = shell;
        _strings = strings;
    }

    /// <inheritdoc />
    public async Task<bool> ConfirmAsync(string title, string message, string confirmText)
    {
        if (_shell.XamlRoot is not { } root)
        {
            return false;
        }

        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            PrimaryButtonText = confirmText,
            CloseButtonText = _strings.Get("Dialog_Cancel"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = root
        };

        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    /// <inheritdoc />
    public async Task ShowErrorAsync(string title, string message)
    {
        if (_shell.XamlRoot is not { } root)
        {
            return;
        }

        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            CloseButtonText = _strings.Get("Dialog_Ok"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = root
        };

        await dialog.ShowAsync();
    }
}
