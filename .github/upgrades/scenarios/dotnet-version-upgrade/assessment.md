# Projects and dependencies analysis

This document provides a comprehensive overview of the projects and their dependencies in the context of upgrading to .NETCoreApp,Version=v11.0.

Detailed findings live alongside this file in `assessment/`. This page is the index: read it first, then open only the documents you need.

## Table of Contents

- [Executive Summary](#executive-summary)
  - [Highlevel Metrics](#highlevel-metrics)
  - [Projects Compatibility](#projects-compatibility)
  - [Package Compatibility](#package-compatibility)
  - [API Compatibility](#api-compatibility)
- [Top API Migration Challenges](#top-api-migration-challenges)
  - [Technologies and Features](#technologies-and-features)
  - [Most Frequent API Issues](#most-frequent-api-issues)
- [Detailed Reports](#detailed-reports)
  - [Projects Relationship Graph](assessment/project-graph.md)
  - [Aggregate NuGet packages details](assessment/nuget/aggregate-packages.md)
  - [Most Frequent API Issues (complete list)](assessment/api-issues/most-frequent-api-issues.md)
  - [Project Details](#project-details)

## Executive Summary

### Highlevel Metrics

| Metric | Count | Status |
| :--- | :---: | :--- |
| Total Projects | 4 | All require upgrade |
| Total NuGet Packages | 33 | 2 need upgrade |
| Total Code Files | 77 |  |
| Total Code Files with Incidents | 51 |  |
| Total Lines of Code | 7582 |  |
| Total Number of Issues | 350 |  |
| Proposed Target Framework | net11.0--windows10.0.19041.010.0.19041, net11.0-windows10.0.19041 |  |
| Estimated LOC to modify | 342+ | at least 4.5% of codebase |

### Projects Compatibility

| Project | Target Framework | Difficulty | Test Coverage | Package Issues | API Issues | Binding Issues | Est. LOC Impact | Description |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| [EscapeReality.Cs.csproj](assessment/projects/EscapeReality.Cs.md) | net10.0-windows10.0.19041.0 | 🟡 Medium | 🧪 Recommended | 1 | 135 | 0 | 135+ | Wpf, Sdk Style = True |
| [tools\AutonomyConfig.Tests\AutonomyConfig.Tests.csproj](assessment/projects/AutonomyConfig.Tests.md) | net10.0-windows10.0.19041.0 | 🟢 Low | — | 1 | 6 | 0 | 6+ | DotNetCoreApp, Sdk Style = True |
| [tools\patch\EscapeReality.Cs.csproj](assessment/projects/EscapeReality.Cs-2.md) | net10.0-windows10.0.19041.0 | 🟡 Medium | 🧪 Recommended | 1 | 119 | 0 | 119+ | Wpf, Sdk Style = True |
| [verification\Verification.csproj](assessment/projects/Verification.md) | net10.0-windows10.0.19041.0 | 🟢 Low | 🧪 Recommended | 1 | 82 | 0 | 82+ | Wpf, Sdk Style = True |

🧪 **Test Coverage** — projects risky enough to add behavior-locking tests before upgrading, to catch regressions the upgrade may introduce. Requires the **dotnet-test** plugin.

### Package Compatibility

| Status | Count | Percentage |
| :--- | :---: | :---: |
| ✅ Compatible | 31 | 93.9% |
| ⚠️ Incompatible | 1 | 3.0% |
| 🔄 Upgrade Recommended | 1 | 3.0% |
| ***Total NuGet Packages*** | ***33*** | ***100%*** |

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 113 | High - Require code changes |
| 🟡 Source Incompatible | 145 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 84 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 16990 |  |
| ***Total APIs Analyzed*** | ***17332*** |  |

## Top API Migration Challenges

### Technologies and Features

| Technology | Issues | Percentage | Migration Path |
| :--- | :---: | :---: | :--- |
| GDI+ / System.Drawing | 135 | 39.5% | System.Drawing APIs for 2D graphics, imaging, and printing that are available via NuGet package System.Drawing.Common. Note: Not recommended for server scenarios due to Windows dependencies; consider cross-platform alternatives like SkiaSharp or ImageSharp for new code. |
| WPF (Windows Presentation Foundation) | 43 | 12.6% | WPF APIs for building Windows desktop applications with XAML-based UI that are available in .NET on Windows. WPF provides rich desktop UI capabilities with data binding and styling. Enable Windows Desktop support: Option 1 (Recommended): Target net9.0-windows; Option 2: Add <UseWindowsDesktop>true</UseWindowsDesktop>. |
| Windows Forms | 33 | 9.6% | Windows Forms APIs for building Windows desktop applications with traditional Forms-based UI that are available in .NET on Windows. Enable Windows Desktop support: Option 1 (Recommended): Target net9.0-windows; Option 2: Add <UseWindowsDesktop>true</UseWindowsDesktop>; Option 3 (Legacy): Use Microsoft.NET.Sdk.WindowsDesktop SDK. |

### Most Frequent API Issues

| API | Count | Percentage | Category |
| :--- | :---: | :---: | :--- |
| T:System.Drawing.Bitmap | 21 | 6.1% | Source Incompatible |
| T:System.Drawing.Imaging.ImageFormat | 18 | 5.3% | Source Incompatible |
| P:System.Environment.TickCount64 | 16 | 4.7% | Behavioral Change |
| T:System.Drawing.Imaging.PixelFormat | 12 | 3.5% | Source Incompatible |
| T:System.Windows.Forms.Screen | 12 | 3.5% | Binary Incompatible |
| M:System.Text.Json.JsonSerializer.Deserialize''1(System.String,System.Text.Json.JsonSerializerOptions) | 11 | 3.2% | Behavioral Change |
| T:System.Windows.Interop.HwndSource | 10 | 2.9% | Binary Incompatible |
| M:System.Drawing.Image.Save(System.IO.Stream,System.Drawing.Imaging.ImageFormat) | 9 | 2.6% | Source Incompatible |
| M:System.IO.MemoryStream.#ctor | 9 | 2.6% | Behavioral Change |
| P:System.Drawing.Imaging.ImageFormat.Png | 9 | 2.6% | Source Incompatible |

The table above is the top 10. See [the complete list](assessment/api-issues/most-frequent-api-issues.md) for every affected API.

## Detailed Reports

- [Projects Relationship Graph](assessment/project-graph.md)
- [Aggregate NuGet packages details](assessment/nuget/aggregate-packages.md)
- [Most Frequent API Issues (complete list)](assessment/api-issues/most-frequent-api-issues.md)

### Project Details

- [EscapeReality.Cs.csproj](assessment/projects/EscapeReality.Cs.md)
- [tools\AutonomyConfig.Tests\AutonomyConfig.Tests.csproj](assessment/projects/AutonomyConfig.Tests.md)
- [tools\patch\EscapeReality.Cs.csproj](assessment/projects/EscapeReality.Cs-2.md)
- [verification\Verification.csproj](assessment/projects/Verification.md)


