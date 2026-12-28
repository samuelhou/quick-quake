# Development · 开发说明

## Build and test

Use a Windows desktop with .NET Framework 4.8. From the repository root in PowerShell, run

```powershell
.\build.cmd
.\build.cmd test
```

The batch file uses the Windows .NET Framework MSBuild toolchain, preferring Framework64. It compiles UTF-8 C# and XAML, embeds the badge and icon, and produces `src\bin\QuickQuake.exe`. No NuGet restore or .NET SDK is required.

测试程序为 `src\bin\tests\Smoke.exe`，在 `src\bin\tests\results` 下生成独立配置、缓存、测试包和截图。可在关闭测试后清理该目录。界面测试需要 Windows 桌面会话。测试不会启动 Steam 或游戏。

| Area | Implementation | Checks |
| --- | --- | --- |
| Startup, localization and window bounds | [App](src/App.cs), [MainWindow](src/MainWindow.xaml.cs), [Language](src/Language.cs), [WindowBounds](src/WindowBounds.cs) | [Smoke](tests/Smoke.cs) runs a hidden WPF window, compares monitor work area, switches languages and measures text baselines. |
| Maps and previews | [Maps](src/Maps.cs), [PK3 reader](src/Maps.Pk3.cs), [MapBrowser](src/MapBrowser.xaml.cs), [TilePanel](src/TilePanel.cs) | [MapsTest](tests/MapsTest.cs) uses synthetic packages and a broken cache. Smoke also checks scrolling and available previews. |
| Commands and shortcuts | [LaunchOptions](src/LaunchOptions.cs), [LaunchService](src/LaunchService.cs) | [LaunchTest](tests/LaunchTest.cs) compares 5,760 command/name pairs and checks temporary Windows shortcuts when Steam is detected. |
| Settings | [AdvancedPanel](src/AdvancedPanel.xaml.cs), [Preferences](src/Preferences.cs), [Theme](src/Theme.xaml) | Smoke covers bot order repair, favorites, input limits, preview and compact layout. |

The suite can use a local game installation or the built-in fallback. Map counts and timings are machine-specific. The command regression fixture hashes UTF-8 records of arguments, a tab, the automatic shortcut name and a line feed. Review intentional changes against the reference before updating its digest.

## Branches and releases

The 2.x `main` branch starts a new history. For an existing 1.x clone, keep any local work and clone the repository into a fresh directory for 2.x. The [legacy/hta branch](https://github.com/samuelhou/quick-quake/tree/legacy/hta) preserves the old source and engine notes.

发布前核对 [程序版本](src/App.cs)、[更新记录](CHANGELOG.md)、双语说明与截图。用干净的检出目录构建，运行测试，并在 Windows 桌面检查缩放、最大化、地图切换及快捷方式。实际进图、准备和分队需另做游戏内验证。

Upload the tested executable, a ZIP with the license, notices and quick start, and SHA-256 checksums for both files. Keep local preferences, test results, shortcuts, game data and extracted previews out of the release. The checksums identify the published binaries. A fresh MSBuild run can produce different bytes.
