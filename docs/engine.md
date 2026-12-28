# 启动顺序与地图判定

[参数与排障](guide.md) · [命令生成器](../src/LaunchOptions.cs) · [地图解析器](../src/Maps.Pk3.cs)

## 为什么同一条规则会出现两次

Steam 接收 `-applaunch 282440` 及后续命令。Quake Live 在 `+map` 时套用对应模式的规则预设（factory），可能覆盖早先的值。同时，部分出生和物品设置在载图时就会用到。

1. 载图前用 `+set` 初始化 Bot、容量与准备阶段。容量取 4 与「Bot 数 + 1」中的较大值。`sv_warmupReadyPercentage 1` 需要全员准备，`g_warmup 10` 设置热身时间。
2. 各变体按需提前设置 `g_instagib`、`g_spawnItemWeapons`、`g_spawnArmor`、`g_startingWeapons`、`g_loadout`。LG 另关掉 Armor、Health、Ammo、Powerup、Holdable、Rune 六类拾取物。冰冻模式在此设置 `g_freeze 1`、`g_gametype 9`。
3. `+map <地图> <模式>` 应用规则预设。随后写完整变体规则，例如 `+fraglimit 30`。此时游戏变量已经注册，可以省略 `set`。
4. 依次设置挑战、思考时间、可选的 Instagib 准度，再拼接用户的附加参数和 `+addbot`。改动这一顺序可能影响 Bot 出生时的属性。
5. `+wait 120 +team F +wait 180 +team F` 给客户端留出连接时间。等待按帧计，第二次加入用于较慢的启动。团队模式两次都指定同一支队伍，以免重复自动选队导致换边。

例如，旧版项目在 TDM 中曾观察到，载图前指定的 `g_loadout 0` 和 `fraglimit 50` 会被预设改回 1 和 150。载图后再指定，就能保留 0 和 50。回归测试验证命令内容与顺序，实际游戏效果仍需在对应模式中检查。

## 地图如何进入「本模式」

启动器从 Steam 根目录和 `steamapps\libraryfolders.vdf` 寻找游戏，在 `baseq3` 的 PK3 包中读取 `maps/*.bsp`。它提取实体段中 `classname` 的值，避免把普通文本里的同名字符串当成实体。`.arena` 的模式标签可能缺失或过时。

| 模式 ID | 需要的实体 |
| --- | --- |
| `ffa`、`duel`、`tdm`、`ca`、`ft`、`rr` | `info_player_deathmatch` 或 `info_player_start` |
| `race` | `race_point` |
| `ctf` | `team_CTF_redflag` 和 `team_CTF_blueflag` |
| `oneflag` | `team_CTF_neutralflag` |
| `ad` | `team_CTF_redplayer` 和 `team_CTF_blueplayer` |
| `dom` | `team_dom_point` |
| `har` | `team_redobelisk`、`team_blueobelisk`、`team_neutralobelisk` 任一 |

攻防看双方出生点，夺旗看两面旗，二者的地图列表会不同。实体检查用于预筛选，无法保证所有自定义地图可玩。

地图索引按游戏包路径、大小与修改时间分组缓存。加载本地 JPG 和 PNG 预览图时，网格只创建可见区域和邻近行的控件，后台解码缩略图。截图中的地图数取决于本机安装。
