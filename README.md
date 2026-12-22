# quick-quake — Quake Live 一键开打快捷方式生成器

一个单文件的 Windows 小工具（`.hta`，双击即开、无需安装）：选好游戏模式、地图、bot 数量和难度，一键生成一个快捷方式。以后双击那个快捷方式，Steam 直接把 Quake Live 拉进你预设的地图和模式，bot 已经在里面等着了。

## 它是怎么工作的

Steam 客户端支持

```
steam.exe -applaunch <AppID> [任意参数]
```

这条命令会把后面的参数原样传给游戏。Quake Live 用 idTech 的控制台语法，带 `+` 前缀的命令按顺序执行，于是只要把它们串在命令行上，游戏一启动就自动跑完：

```
"C:\Program Files (x86)\Steam\steam.exe" -applaunch 282440 +set bot_enable 1 ... +map campgrounds ffa +addbot keel 3 F
```

工具本身不注入、不挂钩、不改游戏文件，只做一件事：把界面上的选择拼成这一条命令行，写进 `.lnk` 的 `Arguments` 字段。

![界面](docs/images/ui.png)

## 快速开始

1. 双击 `QL快捷方式生成器.hta`
2. 选模式 → 选地图 → 填 bot 数量 → 拖难度
3. 确认 Steam 路径（默认已填 `C:\Program Files (x86)\Steam\steam.exe`，不对再点「选文件夹」）
4. 点「生成快捷方式」，默认生成在**工具所在目录**
5. 双击生成的 `.lnk` 开打

## 界面

| 控件 | 说明 |
| --- | --- |
| 游戏模式 | 12 个模式全列，切换时会自动换成该模式的常用地图池 |
| 地图 | 该模式的常用图；对不上就用下面的手动输入框覆盖 |
| 手动输入地图名 | 填了就以它为准，可以打任何本地已有的图 |
| bot 数量 | 决斗锁 1，竞速锁 0 并禁用输入框 |
| 难度 | 1 I Can Win / 2 Bring It On / 3 Hurt Me Plenty / 4 Hardcore / 5 Nightmare |
| Instagib | 只给轨道炮和电锯、一枪死。仅对 FFA / TDM 有意义 |
| 快捷方式名称 | 非法字符会被替换成下划线 |
| 保存位置 | 任意目录。默认工具同目录，三个按钮可快速切到程序同目录/桌面/我的文档 |
| Steam 路径 | 默认 C 盘标准安装位置；找不到可点「选文件夹」 |
| 附加启动参数 | 插在 `+map` 之前，写成 `+set xxx yyy` 即可参与本局 |
| 生成快捷方式 | 写完会读回 `.lnk` 校验 `Arguments` 是否以 `-applaunch` 开头 |
| 复制启动命令 | 把等价的命令行放进剪贴板，方便用 Win+R 直接试 |

## 生成的两种参数形态

**普通模式**（例：FFA / 3 bot / 难度 3）

```
-applaunch 282440 +set bot_enable 1 +set bot_dynamicSkill 0 +set bot_minplayers 0
+set com_introPlayed 1 +set g_doWarmup 1 +set sv_warmupReadyPercentage 1
+set dmflags 0 +set timelimit 0 +set fraglimit 30 +set g_loadout 1
+map campgrounds ffa +addbot keel 3 F +addbot wrack 3 F +addbot visor 3 F
```

**Instagib**（照官方内置 factory `iffa` 全套）

```
-applaunch 282440 +set bot_enable 1 ... +set g_doWarmup 1 +set sv_warmupReadyPercentage 1
+set g_dropCmds 0 +set g_spawnArmor 0 +set dmflags 28 +set g_instagib 1
+set g_startingWeapons 65 +set timelimit 15 +set g_allowKill 0 +set fraglimit 50
+set g_overtime 0 +set g_loadout 0
+map campgrounds ffa +addbot keel 3 F ...
```

## 准备阶段：开不开赛由你决定

工具固定带这两条：

```
+set g_doWarmup 1 +set sv_warmupReadyPercentage 1
```

`sv_warmupReadyPercentage` 默认是 0.51，只要已准备人数过半，准备阶段就会结束；而 bot 默认是自动 ready 的（`bot_autoready 1`），几个 bot 一进来就轻松过线。拉到 1 之后 bot 凑不满，开赛与否完全取决于你自己按不按 F3。

细节见 [docs/03-引擎机制.md](docs/03-引擎机制.md)。

## 前提与限制

- **Steam 必须在运行**（缩在托盘也算）。Steam 没启动时 `-applaunch` 的命令会被丢掉，表现是只把 Steam 主窗口拉到前台——这一层本工具不做兜底。
- **游戏要先关着**。QL 已经在跑时，Steam 一般只把窗口切前台，参数被丢弃。
- **地图必须是本地已有的**，否则游戏退回主菜单而不是报错。
- 参数总长在 8 个 bot 时约 500 字符，写进 `.lnk` 没问题；超过 900 字符界面会提示减少 bot 数。
- 部分 cvar 带 archived 标记，会写回配置、跨次启动生效。工具已经在两个分支里显式给值，避免互相污染；历史残留需要手动清一次，见排障文档。

## 目录结构

```
quick-quake/
├── QL快捷方式生成器.hta      # 工具本体，单文件，无依赖
├── README.md
├── CHANGELOG.md
└── docs/
    ├── 01-参数参考.md        # 每条 cvar 的作用、默认值、是否 archived
    ├── 02-排障.md            # 按现象查原因
    └── 03-引擎机制.md        # 赛前阶段、archived、Steam 三条启动通道
```

## 环境

- Windows（HTA 由系统自带的 `mshta.exe` 宿主，不需要额外运行时）
- 代码是 JScript/ES5，刻意避开 `let`、`gap`、flex 之外的新特性，并加了 `<meta http-equiv="X-UA-Compatible" content="IE=edge">` 摆脱 HTA 默认的 IE7 模式
- 文件为 UTF-8 带 BOM
