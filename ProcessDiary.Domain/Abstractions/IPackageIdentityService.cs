namespace ProcessDiary.Domain.Abstractions;

/// <summary>Identifies whether the application is running with package identity.</summary>
public interface IPackageIdentityService
{
    /// <summary>Gets whether the current process has MSIX package identity.</summary>
    bool IsPackaged { get; }
}
