using System.Globalization;
using Windows.ApplicationModel.Resources;

namespace ProcessDiary.Services;

/// <summary>Resolves localized values from the WinRT MRT Core resource catalog.</summary>
public sealed class LocalizedStrings : ILocalizedStrings
{
    private readonly ResourceLoader _resources = ResourceLoader.GetForViewIndependentUse("Resources");

    /// <inheritdoc />
    public string Get(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        // Resource names never contain dots: MRT would turn a dot into a resource hierarchy
        // level, and XAML x:Uid values with dots are not applied at all.
        string value = _resources.GetString(key);
        if (string.IsNullOrEmpty(value))
        {
            throw new InvalidOperationException($"The localization resource '{key}' is missing or empty.");
        }

        return value;
    }

    /// <inheritdoc />
    public string Get(string key, params object[] arguments) =>
        string.Format(CultureInfo.CurrentUICulture, Get(key), arguments);
}
