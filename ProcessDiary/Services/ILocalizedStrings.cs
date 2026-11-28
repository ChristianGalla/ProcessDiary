namespace ProcessDiary.Services;

/// <summary>Provides localized, culture-formatted user interface strings.</summary>
public interface ILocalizedStrings
{
    /// <summary>Gets the nonempty localized value for a resource key.</summary>
    /// <param name="key">The stable resource key.</param>
    /// <returns>The localized value.</returns>
    string Get(string key);

    /// <summary>Gets and formats a localized value for a resource key.</summary>
    /// <param name="key">The stable resource key.</param>
    /// <param name="arguments">The values inserted into the resource format.</param>
    /// <returns>The formatted localized value.</returns>
    string Get(string key, params object[] arguments);
}
