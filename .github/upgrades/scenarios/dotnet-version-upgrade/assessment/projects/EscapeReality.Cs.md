# EscapeReality.Cs.csproj

[← Back to the assessment index](../../assessment.md)

## Project Info

- **Current Target Framework:** net10.0-windows10.0.19041.0
- **Proposed Target Framework:** net11.0-windows10.0.19041
- **SDK-style**: True
- **Project Kind:** Wpf
- **Dependencies**: 0
- **Dependants**: 1
- **Number of Files**: 34
- **Number of Files with Incidents**: 18
- **Lines of Code**: 2438
- **Estimated LOC to modify**: 135+ (at least 5.5% of the project)

## Related Projects

**Depended on by (1)** — projects that reference this one:

- [C:\Users\boneh\EscapeReality.Cs\tools\AutonomyConfig.Tests\AutonomyConfig.Tests.csproj](../projects/AutonomyConfig.Tests.md)

## Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph upstream["Dependants (1)"]
        P2["<b>📦&nbsp;AutonomyConfig.Tests.csproj</b><br/><small>net10.0-windows10.0.19041.0</small>"]
        click P2 "../projects/AutonomyConfig.Tests.md"
    end
    subgraph current["EscapeReality.Cs.csproj"]
        MAIN["<b>📦&nbsp;EscapeReality.Cs.csproj</b><br/><small>net10.0-windows10.0.19041.0</small>"]
        click MAIN "../projects/EscapeReality.Cs.md"
    end
    P2 --> MAIN

```

## API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 56 | High - Require code changes |
| 🟡 Source Incompatible | 48 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 31 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 5470 |  |
| ***Total APIs Analyzed*** | ***5605*** |  |

## NuGet Package Issues

| Package | Current Version | Suggested Version | Severity | Issue |
| :--- | :---: | :---: | :---: | :--- |
| Microsoft.Data.Sqlite | 10.0.16 | 11.0.1 | 🟡 Potential | NuGet package upgrade is recommended |

Every project affected by these packages, and the versions the repository settles on: [aggregate NuGet packages](../nuget/aggregate-packages.md).

## Project Technologies and Features

| Technology | Issues | Percentage | Migration Path |
| :--- | :---: | :---: | :--- |
| WPF (Windows Presentation Foundation) | 22 | 16.3% | WPF APIs for building Windows desktop applications with XAML-based UI that are available in .NET on Windows. WPF provides rich desktop UI capabilities with data binding and styling. Enable Windows Desktop support: Option 1 (Recommended): Target net9.0-windows; Option 2: Add <UseWindowsDesktop>true</UseWindowsDesktop>. |
| GDI+ / System.Drawing | 45 | 33.3% | System.Drawing APIs for 2D graphics, imaging, and printing that are available via NuGet package System.Drawing.Common. Note: Not recommended for server scenarios due to Windows dependencies; consider cross-platform alternatives like SkiaSharp or ImageSharp for new code. |
| Windows Forms | 11 | 8.1% | Windows Forms APIs for building Windows desktop applications with traditional Forms-based UI that are available in .NET on Windows. Enable Windows Desktop support: Option 1 (Recommended): Target net9.0-windows; Option 2: Add <UseWindowsDesktop>true</UseWindowsDesktop>; Option 3 (Legacy): Use Microsoft.NET.Sdk.WindowsDesktop SDK. |

