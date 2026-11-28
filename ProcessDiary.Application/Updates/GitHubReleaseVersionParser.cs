namespace ProcessDiary.Application.Updates;

/// <summary>Parses GitHub release tags into comparable version values.</summary>
public static class GitHubReleaseVersionParser
{
    /// <summary>Parses a release tag such as v1.2.3.</summary>
    /// <param name="tag">The GitHub release tag.</param>
    /// <returns>The numeric major, minor, and build version.</returns>
    public static Version Parse(string tag)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);

        string versionText = tag.Trim().TrimStart('v', 'V');
        int suffixIndex = versionText.IndexOfAny(['-', '+']);
        if (suffixIndex >= 0)
        {
            versionText = versionText[..suffixIndex];
        }

        if (!Version.TryParse(versionText, out Version? version) || version.Build < 0)
        {
            throw new FormatException($"GitHub release tag '{tag}' is not a valid semantic version.");
        }

        return new Version(version.Major, version.Minor, version.Build);
    }
}
