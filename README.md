# ProcessDiary

[![GitHub release (latest SemVer)](https://img.shields.io/github/v/release/ChristianGalla/ProcessDiary?label=Latest%20release%20version)](https://github.com/ChristianGalla/ProcessDiary/releases/latest)
[![GitHub Release Date](https://img.shields.io/github/release-date/ChristianGalla/ProcessDiary?label=Latest%20release%20date)](https://github.com/ChristianGalla/ProcessDiary/releases/latest)
[![GitHub](https://img.shields.io/github/license/ChristianGalla/ProcessDiary?label=License)](https://github.com/ChristianGalla/ProcessDiary/blob/master/LICENSE.txt)
[![GitHub Downloads (all assets, all releases)](https://img.shields.io/github/downloads/ChristianGalla/ProcessDiary/total?label=Downloads)](https://github.com/ChristianGalla/ProcessDiary/releases/latest)
[![GitHub Actions Workflow Status](https://img.shields.io/github/actions/workflow/status/ChristianGalla/ProcessDiary/tests.yml?label=Build%20%26%20Test)](https://github.com/ChristianGalla/ProcessDiary/actions/workflows/tests.yml)

ProcessDiary is a Windows 11 desktop app that builds a visual diary of your computer activity: screenshots plus the applications you used, organized into a browsable timeline.

It is a transparent journaling tool, not a surveillance tool.

View your recorded sessions and screenshots:

![Timeline](/assets/images/Timeline.png)

View your total duration per application:

![Statistics](/assets/images/Statistics.png)

## Features

- Periodic screenshots of your activity
- Application sessions showing which application was in the foreground and for how long
- Timeline and statistics views
- Pause, resume, and delete recorded data at any time

## Supported languages

- English (United States)
- German (Germany)

## Privacy

ProcessDiary stores data locally only. It never logs keystrokes, captures passwords or clipboard contents, or runs in a hidden mode. Screenshot contents are never written to logs.

- **User-controlled:** you decide when recording starts, pauses, and what is deleted.
- **Local-first:** all data stays on your computer. Nothing is sent over the network.
- **Transparent:** recording status is always visible.

## System requirements

- Windows 11, version 21H2 or later (build 22000 or later)
- An x64 or ARM64 processor

## Download and install

1. Open the [latest release](https://github.com/ChristianGalla/ProcessDiary/releases/latest).
2. Download the MSI for your processor architecture and deployment type.
   - **Self-contained:** includes the required application runtimes and does not require a separate .NET Desktop Runtime.
   - **Framework-dependent:** requires the .NET 10 Desktop Runtime.
3. Run the MSI and follow the Windows installer prompts.

## Verify a download

ProcessDiary uses [artifact attestation](https://docs.github.com/en/actions/security-for-github-actions/using-artifact-attestations/using-artifact-attestations-to-establish-provenance-for-builds) for release installers and application binaries.

Install the [GitHub CLI](https://github.com/cli/cli#installation), then verify an installer or binary:

```powershell
gh attestation verify --repo ChristianGalla/ProcessDiary ProcessDiary-1.2.0-x64-self-contained.msi
```

Each release also includes an SPDX software bill of materials (SBOM). Verify an installer or binary's SBOM attestation:

```powershell
gh attestation verify --repo ChristianGalla/ProcessDiary --predicate-type https://spdx.dev/Document/v2.3 --format=json ProcessDiary-1.2.0-x64-self-contained.msi
```

## License

See [LICENSE.txt](LICENSE.txt).

## For developers and contributors

### Development environment

- Windows 11, version 21H2 or later (build 22000 or later)
- Visual Studio 2026 with the WinUI / Windows App SDK workload
- .NET 10 SDK

### Technology

- WinUI 3 and Windows App SDK
- .NET 10
- SQLite for local storage
- CommunityToolkit.Mvvm
- Microsoft.Extensions.Hosting, DependencyInjection, and Logging
- NLog
- WiX MSI installer

### Solution structure

| Project | Layer | Purpose |
| --- | --- | --- |
| `ProcessDiary` | UI | WinUI 3 views and view models |
| `ProcessDiary.Application` | Application | Use cases, services, commands, DTOs |
| `ProcessDiary.Domain` | Domain | Entities, business rules, interfaces |
| `ProcessDiary.Infrastructure` | Infrastructure | SQLite, Windows APIs, screenshot capture, process detection |
| `ProcessDiary.Installer` | Installer | WiX project that builds the MSI |
| `ProcessDiary.Tests` | Tests | Unit and integration tests |

The Domain layer has no dependency on WinUI. Win32 code is isolated behind interfaces in Infrastructure.

### Build and run

1. Clone the repository.
2. Open `ProcessDiary.slnx` in Visual Studio.
3. Set `ProcessDiary` as the startup project.
4. Build and run with F5.

### Run tests

```powershell
dotnet test
```

### Lint and format

The repository uses the .NET SDK analyzers and `dotnet format` with the shared `.editorconfig` policy. `ProcessDiary.Format.slnf` excludes the WiX installer because `dotnet format` can only load C# and Visual Basic projects. Build the C# workspace first so project-reference assemblies are available, then run the formatter in auto-fix mode:

```powershell
dotnet build ProcessDiary.Format.slnf -c Debug -p:Platform=x64
dotnet format ProcessDiary.Format.slnf --no-restore
```

Verify that no C# formatting or warning-level lint issues remain, matching CI:

```powershell
dotnet format ProcessDiary.Format.slnf --no-restore --verify-no-changes --severity warn
```

Lint GitHub Actions workflows with the official actionlint container:

```powershell
docker run --rm -v "${PWD}:/repo" -w /repo rhysd/actionlint:latest -color
```

CI uses a semantic release tag, while the existing Dependabot GitHub Actions configuration proposes updates without requiring hash maintenance. actionlint does not provide auto-fix; correct reported workflow diagnostics manually. The .NET SDK version is pinned in `global.json`, and both local and CI commands use that version.

### Generate third-party licenses

The About page expects generated dependency license notices in `ProcessDiary/Licenses`. These files are ignored by Git and generated automatically by the release workflow.

From the repository root, run:

```powershell
.\Build\Export-ThirdPartyLicenses.ps1
```

The script installs the `nuget-license` .NET tool if needed, downloads dependency license files, installs Pandoc if conversion is required, and writes `ProcessDiary/Licenses/Licenses.json`. Run it after restore and before publishing or building the installer.

### Build the installer

The MSI packages the published app, so publish it first. Building `ProcessDiary.Installer` without published files produces warnings and an empty MSI.

Run from the repository root:

```powershell
msbuild ProcessDiary/ProcessDiary.csproj /t:Restore,Publish /p:Configuration=Release /p:Platform=x64 /p:RuntimeIdentifier=win-x64 /p:WindowsPackageType=None /p:EnableMsixTooling=false /p:PublishProfile= /p:PublishDir="$PWD\artifacts\publish\"
dotnet build ProcessDiary.Installer/ProcessDiary.Installer.wixproj -c Release -p:Platform=x64
```

The MSI is written to `ProcessDiary.Installer\bin\x64\Release`. Use `ARM64` / `win-arm64` for ARM64. Add `/p:SelfContained=true` or `/p:SelfContained=false` to the publish command to bundle or omit the .NET runtime.
