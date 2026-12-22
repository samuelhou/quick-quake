# quick-quake — Quake Live 一键开打

单文件 Windows 小工具（`.hta`，双击即开、无需安装）：选模式、选地图、定 bot 数量与难度，然后**生成快捷方式**或**立即启动**。以后双击那个快捷方式，Steam 直接把游戏拉进预设地图和模式，bot 已经在里面等着。

![界面](docs/images/ui.png)

## 它是怎么工作的

Steam 客户端支持

```
steam.exe -applaunch <AppID> [任意参数]
```

这条命令把后面的参数原样传给游戏。Quake Live 用 idTech 的控制台语法，带 `+` 前缀的命令按顺序执行，于是只要把它们串在命令行上，游戏一启动就自动跑完：

```
"C:\Program Files (x86)\Steam\steam.exe" -applaunch 282440 +set bot_enable 1 ... +map campgrounds ffa +addbot keel 3 F
```

工具只做一件事：把界面上的选择拼成这一条命令行，写进 `.lnk` 的 `Arguments` 字段，或者直接 `Run` 出去。

## 快速开始

1. 双击 `quick-quake.hta`
2. 左栏选模式、定 bot 与难度；中栏点地图（可以先在输入框里筛）
3. 确认 Steam 路径（默认 C 盘标准位置，不对点右侧 `…` 选目录）
4. 点 `GENERATE` 生成快捷方式，或 `LAUNCH` 直接开打

## 界面

**左栏**

| 控件 | 说明 |
| --- | --- |
| MODE | 12 个模式全列，切换时中栏按该模式过滤地图 |
| BOTS | 决斗锁 1，竞速锁 0 |
| SKILL | 1 I Can Win / 2 Bring It On / 3 Hurt Me Plenty / 4 Hardcore / 5 Nightmare |
| INSTAGIB | Rail + Gauntlet，一枪死 |
| NAME | 快捷方式文件名，手改之后就不再跟着地图变 |
| STEAM.EXE | 默认 C 盘标准位置；找不到就读注册表 |
| EXTRA ARGS | 附加参数，插在 `+map` 之前 |
| SCAN | 本机游戏目录 / 找到的地图数 / 有预览图的地图数 |

**中栏 MAPS**

- 列表来自**本机真实枚举**：扫 `baseq3/*.pk3` 里的 `maps/*.bsp`，装了多少张就是多少张
- 启动先读上次的扫描缓存，列表瞬间就有；`pk3` 在后台校验，改过的包才重扫
- 默认不碰图片。要看图按表头的 `THUMBS`：交给 PowerShell + .NET `ZipArchive` 抽取到 `%TEMP%\quick-quake\th\`，HTA 只负责起进程和贴 `file://` 图，不占主线程
- 缩略图取自 pk3 的 `levelshots/`，也就是进图载入画面那张；JPG/PNG 直接显示，TGA/DDS 留占位块
- 顶部输入框即时筛选，空格分隔多词，例如 `blood ca`
- `ALL` 关掉后只显示当前模式可用的图；模式标签取自 pk3 里的 `scripts/*.arena`
- 输入的名字没有精确命中时，列表末尾会多出「USE AS MAP」一行，可以直接拿它当图名
- 本机实测（`baseq3` 两个包，其中 `pak00.pk3` 单包 917MB）：首次扫描 6.1s 落盘 149 图 / 174 预览；有缓存后约 2s 出完整列表；`THUMBS` 全量抽图 12s 内出 174 张 jpg

**右栏**

- `GENERATE` 生成 `.lnk`（固定在本工具同目录），`LAUNCH` 直接启动，两个按钮同权重
- COMMAND 实时显示完整命令行，`copy command` 复制后可粘到 Win+R 验证

## 准备阶段：开不开赛由你决定

工具固定带这两条：

```
+set g_doWarmup 1 +set sv_warmupReadyPercentage 1
```

`sv_warmupReadyPercentage` 默认 0.51，只要已准备人数过半，准备阶段就结束；而 bot 默认自动 ready（`bot_autoready 1`），几个 bot 一进来就过线。拉到 1 之后 bot 凑不满，开赛与否取决于你按不按 F3。`bot_autoready` 不动它——那是 bot 的默认行为，不替玩家改。

## 前提与限制

- **Steam 必须在运行**（托盘也算）。Steam 没启动时 `-applaunch` 的命令被丢弃，表现是只把 Steam 主窗口拉到前台。
- **游戏要先关着**。QL 已经在跑时，Steam 一般只切窗口，参数丢弃。
- **地图必须是本地已有的**，否则游戏退回主菜单而不是报错。
- 部分 cvar 带 archived 标记，会写回配置、跨次启动生效；工具在两个分支里显式给值避免互相污染，历史残留要手动清一次，见排障文档。
- 首次启动要把 `baseq3` 下的 pk3 整包读一遍（这些包加起来是 GB 级），之后走缓存秒开。缓存位置见排障文档。
- 找不到 Quake Live 目录时，地图列表回落到内置清单，且没有预览图。

## 目录结构

```
quick-quake/
├── quick-quake.hta         # 工具本体，单文件，无依赖
├── README.md
├── CHANGELOG.md
├── tools/
│   ├── bump.sh             # 改版本号：只改 HTA 里两处，界面从它读
│   └── test-args.js        # 参数回归：12 模式 × insta，node 直接跑
└── docs/
    ├── 01-参数参考.md       # 每条 cvar 的作用、默认值、是否 archived
    ├── 02-排障.md           # 按现象查原因
    ├── 03-引擎机制.md       # 赛前阶段、archived、启动通道、地图枚举
    └── images/ui.png
```

## 自测

```bash
node tools/test-args.js
# 模式 12: ffa duel tdm ca ctf oneflag ft dom har ad rr race
# ALL PASS（12 模式 × insta 开关 + 边界）
```

脚本从 `quick-quake.hta` 里直接抽 `MODES` / `BOT_NAMES` / `buildArgs` 来跑，不复制一份逻辑，改了拼参代码它会立刻报错。它只覆盖「参数拼得对不对」，进游戏能不能开打是另一回事。

## 发版

```bash
tools/bump.sh 1.2.0                       # 改 version 与 var VERSION
# 手写 CHANGELOG 一节，然后
git add -A && git commit -m '1.2.0: …' && git tag v1.2.0
git archive v1.2.0 -o quick-quake-1.2.0.zip
```

界面右上角 `v1.1.9 · APPID 282440` 读的就是 `var VERSION`，别在两处各写一遍。

## 环境

- Windows（HTA 由系统自带的 `mshta.exe` 宿主，不需要额外运行时）
- JScript/ES5，刻意避开 `let`、`gap` 等新特性，并加 `<meta http-equiv="X-UA-Compatible" content="IE=edge">` 摆脱 HTA 默认的 IE7 模式
- 文件为 UTF-8 带 BOM
