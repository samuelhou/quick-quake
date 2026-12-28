# Match settings and troubleshooting

[Home](../README.en.md) · [简体中文](guide.md)

## Practice rules

| Variant | Rules | `timelimit` | `fraglimit` |
| --- | --- | ---: | ---: |
| DEFAULT | Loadouts, map weapons and finite ammo | 0 | 30 |
| LG DUEL | Lightning gun, infinite ammo and lifesteal, no map weapons or pickups | 0 | 30 |
| INSTAGIB | One-hit kills, no loadouts or overtime | 15 | 50 |

These are the values sent to the game. Time is in minutes, with 0 for unlimited. Round and objective modes have their own win conditions. To practice lightning gun 1v1, pair the LG DUEL variant with the Duel mode.

| Setting | Effect |
| --- | --- |
| Bot count | Picks from the start of the roster, left to right and top to bottom. Duel locks the count to one. Use zero for solo Race practice. |
| Skill | Five fixed levels. INSTAGIB also sets `bot_instaGibAimSkill` to 0.2, 0.4, 0.6, 0.8 or 1.0 respectively. |
| Challenge | `bot_challenge` starts at 1. Choose 0 to turn it off. |
| Think time | `bot_thinktime` defaults to 100 ms and accepts 0–1000 ms. |
| Teams | Bots alternate between red and blue, starting with red. You join blue with an odd bot count and red with an even count. |

In **Advanced settings**, enter a single line in **Extra commands**, for example `+timelimit 10 +fraglimit 20`. These commands run after the built-in rules and before bots join. You can copy the full command below. Use commands you understand, as the game can persist some settings.

## Common issues

**The game didn't load the match.** Sign in to Steam and wait for Quake Live to exit fully before launching. If only Steam opens, wait until it's ready and try again. If you see JOIN MATCH, join manually. Press F3 to ready up or use your own `readyup` binding.

**Only 52 maps or missing previews.** Check the source in the lower left. The built-in catalog has names and estimated mode tags only. Browse to `steam.exe` in **Advanced settings**, check the game folder and select **Rescan**. You can also extract missing previews there. To rebuild a damaged cache, close Quick-Quake and remove only `%LOCALAPPDATA%\QuickQuake\maps` before restarting.

**A favorite disappeared.** Favorites follow the mode filter. Switch to **All** to see supported modes. To play an unlisted map, type its internal name, such as `my_map`, without the `.bsp` extension. Manual entries skip installation and compatibility checks.

**The shortcut won't save.** Use a writable folder, check the Steam path and try fewer bots or shorter extra commands. Quick-Quake asks before replacing an existing shortcut and verifies the saved arguments in a temporary file first.

**A shortcut lost its icon.** Shortcuts point directly to Steam. The icon comes from `quick-quake.ico` beside the launcher when available, otherwise from the EXE. Recreate the shortcut after moving the files.
