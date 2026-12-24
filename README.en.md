# quick-quake

**Itching for a round of Quake Live, but stuck scrolling maps and adding bots one by one? Not anymore.** No list-scrolling, no waiting around — set the match up once (mode, map, bots), save it as a shortcut, and double-click straight into it.

A single Windows file (`.hta`): double-click to run. Nothing to install, no network, no game files touched.

Version **1.4.18** · 2026-12-24 · [中文](README.md)

![Interface](docs/images/ui.png)

## What it does

- **Straight into the match**: 12 modes and 149 local maps. Configure the round — bots included — and save it as a `.lnk`, so double-clicking later drops you into exactly that setup.
- **Three variants**: leave the mode alone (`DEFAULT`), lightning gun only with infinite ammo and 100% vampiric damage (`LG DUEL`), or one-shot railgun (`INSTAGIB`, with bot aim skill scaled 0.2→1 by difficulty).
- **Bots**: 0–15 of them, five official skill levels, names taken from the official roster. In the advanced panel you can drag the name tags to change the join order — names are pulled from the top of that order — and set challenge mode (`bot_challenge`) and think time (`bot_thinktime`).
- **The map waits for you**: bots never fill the ready count, so the match starts when you hit ready — and in race you can run a solo timed run with 0 bots.

## Getting started

Requires Windows and Quake Live installed through Steam. Grab the latest `quick-quake-X.Y.Z.zip` from [Releases](https://github.com/samuelhou/quick-quake/releases), unzip `quick-quake.hta` out of it, drop it in any folder, and double-click:

1. Filter and pick a map in the left pane
2. Set mode, variant, bot count and skill in the right pane
3. Hit `GENERATE` for a shortcut, or `LAUNCH` to play right away

The Steam path defaults to `C:\Program Files (x86)\Steam\steam.exe`; change it in the advanced panel if that's wrong. The shortcut lands in the same folder as the `.hta` — move the file and the shortcut follows.

**Two things before the first run**: Steam must be running (tray is enough), and the game must be closed. If either is off, the command is dropped silently — the only visible effect is the window coming to the front.

## Docs

| Document | Contents |
| --- | --- |
| [CHANGELOG](CHANGELOG.md) | What changed in each version |
| [docs/01-参数参考](docs/01-参数参考.md) | What every cvar does, and its default |
| [docs/02-排障](docs/02-排障.md) | Troubleshooting by symptom |
| [docs/03-引擎机制](docs/03-引擎机制.md) | Why the parameters are written that way |
| [DEVELOPMENT](DEVELOPMENT.md) | Architecture, build, release |
| [CONTRIBUTING](CONTRIBUTING.md) | Reporting problems and proposing changes |

The deep-reference docs are in Chinese only; the code and its parameter names are English.

## License

[MIT](LICENSE): use it, change it, redistribute it — just keep the copyright and license notice.

Quake Live and Quake are trademarks of id Software LLC / ZeniMax Media. Steam and Valve are trademarks of Valve Corporation. This tool is unofficial, not affiliated with either, and bundles no game assets; third-party attributions are in [THIRD-PARTY-NOTICES](THIRD-PARTY-NOTICES.md).
