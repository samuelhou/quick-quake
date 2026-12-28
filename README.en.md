# Quick-Quake

[简体中文](README.md) · **English**

A Windows launcher for local Quake Live matches. Pick a map, rules and bots, then launch through Steam or save the whole setup as a Windows shortcut.

**[Download QuickQuake.exe](https://github.com/samuelhou/quick-quake/releases/latest/download/QuickQuake.exe)** · [Portable ZIP and SHA-256 checksums](https://github.com/samuelhou/quick-quake/releases/latest) · [Changelog](CHANGELOG.md)

![Quick-Quake ready to start Free for All with three bots on aerowalk](docs/images/ui-en.png)

## Your first match

1. Save `QuickQuake.exe` in a writable folder and run it. You need Windows and .NET Framework 4.8. No installer or administrator rights are required.
2. Sign in to Steam with Quake Live installed and the game fully closed. The first scan reads maps and previews from your local game files. Watch the lower left for progress.
3. For a lightning gun warm-up, search for `campgrounds`, choose **Duel** and **LG DUEL**, then select skill 3. Duel locks the count to one bot.
4. Click **Launch now**. Press **F3** in game to ready up with the default binding. To repeat the session later, use **Create shortcut**. You'll find `QL LG DUEL campgrounds.lnk` next to the launcher.

Upgrading? Close the old launcher and put the EXE in its folder to reuse your favorites and bot order. Quick-Quake starts in English unless your Windows UI is Chinese. Click **English** or **中文** in the title bar to switch at any time.

## Maps and practice settings

| [Map grid](docs/images/grid-en.png) | [Advanced settings](docs/images/advanced-en.png) |
| --- | --- |
| ![LG practice on campgrounds](docs/images/grid-en.png) | ![Bot order, challenge, think time and command preview](docs/images/advanced-en.png) |

- **Maps** support list and grid views, stars and multi-word searches. **Playable** and **Favorites** filter by mode. **All** includes incompatible maps and disables launch and shortcut creation for them. For an unlisted map, type its internal name and select the manual entry.
- **Rules** combine 12 game modes with DEFAULT, LG DUEL or INSTAGIB. Choose 0–15 bots and one of five skill levels. Set Race to zero bots for solo practice.
- **Advanced settings** lets you reorder 33 bots, adjust challenge and think time, add commands, copy the full command line and rename shortcuts. Clear the name to restore automatic naming. **Reset defaults** also resets bot order.

| Action | Keys |
| --- | --- |
| Search maps | Ctrl + F |
| Choose the first result from the search box | Enter or ↓ |
| Open advanced settings | Ctrl + , |
| Move a focused bot | Alt + arrow keys or drag and drop |
| Dismiss a panel or clear search | Esc |

## Local data

Favorites and bot order live in `quick-quake.fav.txt` and `quick-quake.bots.txt` beside the EXE. The language preference and map cache live in `%LOCALAPPDATA%\QuickQuake`. Match settings last for the session. Save a shortcut to keep a preset.

The launcher reads your local game files without modifying them. Quake Live itself can persist some console variables. If you only see the built-in list, browse to `steam.exe` in **Advanced settings** and click **Rescan**.

[Settings and troubleshooting](docs/guide.en.md) · [Build and test](DEVELOPMENT.md) · [Contributing](CONTRIBUTING.md)

Built with C# and WPF. Run `build.cmd` to produce `src\bin\QuickQuake.exe` and `build.cmd test` to run the regression suite.

[MIT license](LICENSE) · [Third-party notices](THIRD-PARTY-NOTICES.md) · Unofficial project, unaffiliated with id Software or Valve.
