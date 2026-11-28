using ProcessDiary.Domain.Abstractions;
using Windows.ApplicationModel;

namespace ProcessDiary.Infrastructure.Platform;

/// <summary>Determines package identity by querying the Windows application model.</summary>
public sealed class PackageIdentityService : IPackageIdentityService
{
    /// <inheritdoc />
    public bool IsPackaged { get; } = DetectPackageIdentity();

    private static bool DetectPackageIdentity()
    {
        try
        {
            _ = Package.Current.Id;
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
