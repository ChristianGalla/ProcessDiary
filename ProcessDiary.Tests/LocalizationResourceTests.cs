using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ProcessDiary.Tests;

/// <summary>Validates localization resource completeness and removal of covered English UI literals.</summary>
public sealed class LocalizationResourceTests
{
    private static readonly Regex PlaceholderPattern = new(@"\{\d+(?::[^}]*)?\}", RegexOptions.Compiled);

    private const string ReferenceLocale = "en-US";

    /// <summary>Verifies that every discovered locale contains exactly the same keys as the reference locale and no empty values.</summary>
    [Fact]
    public void ResourceCatalogs_HaveMatchingCompleteKeys()
    {
        var reference = LoadResources(ReferenceLocale);
        Assert.True(reference.Count > 0, $"The reference resource catalog '{ReferenceLocale}' is empty.");

        var failures = new List<string>();
        foreach (string locale in DiscoverLocales().Where(locale => locale != ReferenceLocale))
        {
            var resources = LoadResources(locale);
            string[] missing = reference.Keys.Except(resources.Keys, StringComparer.Ordinal).Order().ToArray();
            string[] extra = resources.Keys.Except(reference.Keys, StringComparer.Ordinal).Order().ToArray();
            string[] empty = resources.Where(resource => string.IsNullOrWhiteSpace(resource.Value))
                .Select(resource => resource.Key).Order().ToArray();

            if (missing.Length > 0)
            {
                failures.Add($"Missing in {locale}: {string.Join(", ", missing)}");
            }

            if (extra.Length > 0)
            {
                failures.Add($"Not present in {ReferenceLocale} but in {locale}: {string.Join(", ", extra)}");
            }

            if (empty.Length > 0)
            {
                failures.Add($"Empty values in {locale}: {string.Join(", ", empty)}");
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    /// <summary>Verifies that formatting placeholders are preserved in every translated value.</summary>
    [Fact]
    public void ResourceCatalogs_PreserveFormattingPlaceholders()
    {
        var reference = LoadResources(ReferenceLocale);
        var failures = new List<string>();

        foreach (string locale in DiscoverLocales().Where(locale => locale != ReferenceLocale))
        {
            var resources = LoadResources(locale);
            foreach ((string key, string value) in reference)
            {
                if (resources.TryGetValue(key, out string? translated) &&
                    !ExtractPlaceholders(value).Order().SequenceEqual(ExtractPlaceholders(translated).Order()))
                {
                    failures.Add($"Formatting placeholders differ for resource '{key}' in {locale}.");
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private static string[] DiscoverLocales()
    {
        string root = Path.Combine(AppContext.BaseDirectory, "Localization");
        Assert.True(Directory.Exists(root), "Resource catalogs were not copied to the test output.");

        string[] locales = Directory.EnumerateDirectories(root)
            .Where(directory => File.Exists(Path.Combine(directory, "Resources.resw")))
            .Select(directory => Path.GetFileName(directory)!)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Contains(ReferenceLocale, locales);
        return locales;
    }

    /// <summary>Verifies that covered pre-localization user-interface literals do not return to production source.</summary>
    [Fact]
    public void ProductionSources_DoNotContainCoveredEnglishUiLiterals()
    {
        string root = Path.Combine(AppContext.BaseDirectory, "ProductionSource");
        Assert.True(Directory.Exists(root), "Production source content was not copied to the test output.");

        string[] literals =
        [
            "Take screenshot now",
            "No activity was recorded in this period.",
            "Image file not found",
            "Select session",
            "Open in image viewer",
            "Open image location",
            "Delete selected",
            "Last 24 hours",
            "Between two dates",
            "Choose a date.",
            "Choose a start and an end.",
            "The end must not be before the start.",
            "The timeline could not be loaded.",
            "Delete this screenshot?",
            "The screenshot will be deleted permanently.",
            "The screenshot was deleted.",
            "The screenshot could not be deleted.",
            "The image could not be opened.",
            "The image location could not be opened.",
            "Select sessions or screenshots to delete.",
            "Delete selected items?",
            "The selected items were deleted.",
            "Some items could not be deleted.",
            "Choose a full folder path for the screenshots.",
            "The screenshot interval must be at least 5 seconds.",
            "Keep data for at least 1 day.",
            "The horizontal margin cannot be negative.",
            "The vertical margin cannot be negative.",
            "The settings could not be saved. Please try again.",
            "Delete all data?",
            "All data was deleted.",
            "Some data could not be deleted.",
            "Recording stopped because of an error",
            "Start recording",
            "Pause recording",
            "Resume recording",
            "Everything is stored locally on this computer.",
            "The recording status is always visible while ProcessDiary is recording.",
            "Nothing is sent over the network.",
            "You can pause recording and delete your data at any time.",
            "Project on GitHub",
            "ProcessDiary license",
            "Third-party licenses",
            "The ProcessDiary license file is not available.",
            "ProcessDiary update available",
            "View release"
        ];

        var failures = new List<string>();
        foreach (string path in Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
                     .Where(path => Path.GetExtension(path) is ".cs" or ".xaml"))
        {
            string source = RemoveComments(File.ReadAllText(path));
            source = string.Join(Environment.NewLine, source.Split(Environment.NewLine)
                .Where(line => !line.Contains("LogError", StringComparison.Ordinal) &&
                               !line.Contains("LogWarning", StringComparison.Ordinal) &&
                               !line.Contains("LogInformation", StringComparison.Ordinal)));

            foreach (string literal in literals.Where(source.Contains))
            {
                failures.Add($"'{literal}' in {Path.GetRelativePath(root, path)}");
            }
        }

        Assert.Empty(failures);
    }

    private static Dictionary<string, string> LoadResources(string locale)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Localization", locale, "Resources.resw");
        Assert.True(File.Exists(path), $"Resource catalog '{locale}' was not copied to the test output.");
        XDocument document = XDocument.Load(path);

        return document.Descendants("data").ToDictionary(
            element => (string?)element.Attribute("name") ?? throw new InvalidDataException("A resource has no name."),
            element => element.Element("value")?.Value ?? throw new InvalidDataException("A resource has no value."),
            StringComparer.Ordinal);
    }

    private static string[] ExtractPlaceholders(string value) =>
        PlaceholderPattern.Matches(value).Select(match => match.Value).ToArray();

    private static string RemoveComments(string source)
    {
        source = Regex.Replace(source, @"<!--.*?-->", string.Empty, RegexOptions.Singleline);
        source = Regex.Replace(source, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
        return Regex.Replace(source, @"^\s*//.*$|^\s*///.*$", string.Empty, RegexOptions.Multiline);
    }
}
