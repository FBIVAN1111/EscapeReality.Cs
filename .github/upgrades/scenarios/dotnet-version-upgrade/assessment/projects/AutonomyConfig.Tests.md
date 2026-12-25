# tools\AutonomyConfig.Tests\AutonomyConfig.Tests.csproj

[← Back to the assessment index](../../assessment.md)

## Project Info

- **Current Target Framework:** net10.0-windows10.0.19041.0
- **Proposed Target Framework:** net11.0--windows10.0.19041.010.0.19041
- **SDK-style**: True
- **Project Kind:** DotNetCoreApp
- **Dependencies**: 1
- **Dependants**: 0
- **Number of Files**: 11
- **Number of Files with Incidents**: 3
- **Lines of Code**: 398
- **Estimated LOC to modify**: 6+ (at least 1.5% of the project)

## Related Projects

**Depends on (1)** — projects this one references:

- [C:\Users\boneh\EscapeReality.Cs\EscapeReality.Cs.csproj](../projects/EscapeReality.Cs.md)

## Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph current["AutonomyConfig.Tests.csproj"]
        MAIN["<b>📦&nbsp;AutonomyConfig.Tests.csproj</b><br/><small>net10.0-windows10.0.19041.0</small>"]
        click MAIN "../projects/AutonomyConfig.Tests.md"
    end
    subgraph downstream["Dependencies (1)"]
        P1["<b>📦&nbsp;EscapeReality.Cs.csproj</b><br/><small>net10.0-windows10.0.19041.0</small>"]
        click P1 "../projects/EscapeReality.Cs.md"
    end
    MAIN --> P1

```

## API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 6 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 827 |  |
| ***Total APIs Analyzed*** | ***833*** |  |

## NuGet Package Issues

| Package | Current Version | Suggested Version | Severity | Issue |
| :--- | :---: | :---: | :---: | :--- |
| xunit | 2.9.3 | — | 🔵 Optional | NuGet package is deprecated |

Every project affected by these packages, and the versions the repository settles on: [aggregate NuGet packages](../nuget/aggregate-packages.md).

