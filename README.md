# quick-quake — Quake Live 一键开打

单文件 Windows 工具（`.hta`，双击即开、无需安装）：选模式、选地图、定 bot 数量与难度，然后**生成快捷方式**或**立即启动**。以后双击那个快捷方式，Steam 直接把游戏拉进预设地图和模式，bot 已经在里面等着。

当前版本 **1.3.17** · 2026-12-23 · 820×548 无系统标题栏 · 界面中英双语

![界面](docs/images/ui.png)

---

## 目录

- [它是什么](#它是什么)
- [快速开始](#快速开始)
- [界面](#界面)
- [地图从哪来](#地图从哪来)
- [准备阶段：开不开赛由你决定](#准备阶段开不开赛由你决定)
- [前提与限制](#前提与限制)
- [文件写在哪](#文件写在哪)
- [目录结构](#目录结构)
- [自测与发版](#自测与发版)
- [环境](#环境)

---

## 它是什么

Steam 客户端支持这条命令，后面的参数会原样传给游戏：

```
steam.exe -applaunch <AppID> [任意参数]
```

Quake Live 用 idTech 的控制台语法，带 `+` 前缀的命令按顺序执行。于是把整局配置串在命令行上，游戏一启动就自动跑完：

```
"C:\Program Files (x86)\Steam\steam.exe" -applaunch 282440 +set bot_enable 1 ... +map campgrounds ffa +addbot keel 3 F +wait 120 +team F +wait 180 +team F
```

工具只做一件事：把界面上的选择拼成这一条命令行，写进 `.lnk` 的 `Arguments` 字段，或者直接 `Run` 出去。

玩法参数（`dmflags`、`g_instagib`、`g_loadout` 那一套）夹着 `+map` 写两遍：`+map` 之前只写载图那一刻就生效的那几条（`g_instagib` / `g_spawnItemWeapons` / `g_spawnArmor` / `g_startingWeapons` / `g_loadout`，LG 另加六条物品总闸），`+map` 之后再把整块写一遍。`+map <图> <模式>` 会套用该模式的工厂块，而工厂的优先级比命令行里更早的 `+set` 高（`tdm` 的工厂就带着 `g_loadout 1`，会把 instagib 的 `g_loadout 0` 盖掉——bot 于是按选枪套件起手）。实测与机制见 `docs/03` 的「工厂块」一节。

末尾那组 `+wait … +team …` 是让玩家自动落地用的：`+map` 一执行就返回，客户端这时还没连上，`team` 发早了是空转，人会停在 `JOIN MATCH` 那一屏。`wait` 按帧计，延后到连上再入队；写两段是为了覆盖冷启动。组队模式下这里填人少的那一队，非组队填 `F`。

**不做的事**：不用 `steam://` 或 `.url`（会弹自定义参数确认框）、不提供保存位置选择（固定 `.hta` 同目录）、不替你按 ready（见[准备阶段](#准备阶段开不开赛由你决定)）。

## 快速开始

1. 双击 `quick-quake.hta`
2. 左栏筛地图、选地图；右栏定模式、bot 数量与难度
3. 点 `生成快捷方式`，或 `立即启动` 直接开打

快捷方式固定生成在 `.hta` 同目录，想换地方就把整个 `.hta` 挪走，收藏文件跟着走。Steam 路径默认取 `C:\Program Files (x86)\Steam\steam.exe`，不对去 `高级设置` 改。

## 界面

左边找图，右边配这一局。拖动、最小化、关闭都由面板自己实现（机制见 `docs/03`）。

**左栏**

![网格视图](docs/images/ui-grid.png)

| 控件 | 说明 |
| --- | --- |
| 搜索 | 空格分词即时筛，例如 `blood ca` |
| `本模式` / `全部` / `收藏 ☆` | 三态互斥。`本模式` 只列当前模式 + 实体表都放行的地图，`全部` 是本地全部 149 张，`收藏` 只列打过星的。三个 chip 只有中文，英文在悬停提示里（宽度账见 `docs/04`） |
| 计数 | 右侧灰字 `149 / 149`，跟筛选实时变 |
| 列表 / 网格 | 最右两个图标切换；网格是 2 列瓦片 |
| 地图行 | 40px：46×28 预览图、名称、母模式标签、收藏星。点星即收藏，不切换选中 |

**右栏**

| 控件 | 说明 |
| --- | --- |
| 预览 | 16:9，`background-size:cover` 裁切，取 pk3 里的 `levelshots`；TGA/DDS 留占位块 |
| 名称行 | 地图名 + 母模式 + 收藏按钮，与列表里的星标双向同步 |
| 游戏模式 | 12 个模式的下拉是自绘的（原生 `select` 弹层是 Windows 白底，改不动），双列 6 行；右端是这一局的分队/机制提示 |
| 变体 | 模式行右侧三段 chip：`DEFAULT`（照模式原样）/ `LG DUEL`（只留闪电枪、无限弹药、100% 吸血，地图不刷任何物品）/ `INSTAGIB`（Rail + Gauntlet，一枪死）。右上角一行注释随选择切换，组队模式下同样生效 |
| Bot 数量 / 难度 | 步进器 0–15 与 5 格官方难度；决斗锁 1，竞速不锁（0 个 = 准备阶段单人计时） |
| 高级设置 | 右端显示 `默认 · DEFAULT` 或 `已改 n 项 · CHANGED`，点开是覆盖层 |
| 快捷方式 | 只显示相对路径 `.\QL FFA aerowalk.lnk` |
| 生成 / 立即启动 | 46px 主次按钮 |

滚动条同理：documentMode 11 里 `scrollbar-*-color` 已失效，列表、预览框、命令框统一用 `overflow:hidden` + 自绘滑块，滚轮、拖滑块、点空白翻页都能用。

标题栏最左是 22px 徽标，其后是 `QUICK-QUAKE`、版本号与 `QUAKE LIVE LAUNCHER` 副标；右侧只留最小化和关闭。**左侧这一整块可点**，点开「关于」——按在这块上照样能拖窗口，松手时位移超过 4px 就不算点击。

**关于**

点标题栏左侧那一块（徽标、名字、版本号、副标）就是入口，打开的是覆盖层：logo、名字、版本、作者 `samuelhou`，正文两段——它是什么（Quake Live 本地启动器、单文件、不联网、不改游戏文件、地图与预览图从本机 `pak00.pk3` 现读）＋归属声明。每段中文后紧跟同一段英文，只压一档明度，不再另起一层。`ESC`、点空白、`关闭` 都能退出。

![关于](docs/images/ui-about.png)

**高级设置**（覆盖层，ESC 或点遮罩关闭）

![高级设置](docs/images/ui-advanced.png)

快捷方式名、附加参数、Steam 路径、命令行与复制、游戏路径与扫描。附加参数就是原样塞进命令行的额外 cvar，位置在 `+map` 之前，用来试界面没暴露的开关；填了之后那一行显示 `已改 n 项 · CHANGED`，`恢复默认` 清空。

输入框里的字按来源分两档色：预设和自动补全（自动生成的名字、默认 Steam 路径、占位提示）是灰的，只有自己改过的才是正文白——光标进去按 Esc 不算改过，比的是内容跟自动值是否一致。

### 字体与文案

全站六级字号，写在 `<style>` 顶部的注释里，新增文字必须挂到其中一级：

| 级别 | 字号 | 用在哪 |
|---|---|---|
| display | 15 | 当前地图名 |
| title | 13 | 品牌、两个主按钮、步进 `−` `+`、字形 |
| body | 11.5 | 输入框、下拉、地图名、行标题、面板标题 |
| label | 10.5 | 字段标签、段标题、chip、开关、小按钮 |
| meta | 9.5 | 计数、路径、提示、状态、toast |
| en | 8 | 英文小标（`MODE` `SHORTCUT NAME` `GAME PATH`）：大写、1px 字距、不斜体；模式缩写（`FFA` `1F` `A&D`）同档、亮一档 |

等宽（Consolas）只给数据看：地图名、路径、计数、命令行。`<i>` 不再表示斜体，只表示「继承父级、压一档」的英文小标。

文案另有一套口径（一个东西只有一个名字、同类字段同构、名词双语句子单语……），全表在 `docs/04`，改字先改表。

## 地图从哪来

- 列表来自**本机真实枚举**：扫 `baseq3/*.pk3` 里的 `maps/*.bsp`，装了多少张就是多少张
- 扫描跑在独立的隐藏 `powershell.exe` 里（`ZipArchive` 只读中央目录），HTA 从不碰 pk3，只读结果文件：首屏先出界面，进度条跟着走，列表完成后一次性贴上
- 启动先读上次的扫描缓存（按每个包的路径 + 字节数 + 修改时间校验），对得上就毫秒级出全表
- 预览图取自 pk3 的 `levelshots/`，即进图载入画面那张；JPG/PNG 直接显示，TGA/DDS 留占位块。冷扫描结束后自动在后台补一轮，也可在 `高级设置` 里点 `预览图`
- 输入的名字没有精确命中时，列表末尾会多出 `AS-IS` 一行，可以直接拿它当图名
- 本机实测（`baseq3` 两个包，其中 `pak00.pk3` 单包 917MB）：冷扫描 0.8s 得 149 图 / 174 预览；暖启动 616ms 出全表；预览图 155 张 5s 内铺完

## 准备阶段：开不开赛由你决定

工具固定带这两条：

```
+set g_doWarmup 1 +set sv_warmupReadyPercentage 1
```

`sv_warmupReadyPercentage` 默认 0.51，只要已准备人数过半，准备阶段就结束；而 bot 默认自动 ready（`bot_autoready 1`），几个 bot 一进来就过线。拉到 1 之后 bot 凑不满，开赛与否只取决于玩家自己 ready 不 ready。`bot_autoready` 不动它——那是 bot 的默认行为，不替玩家改。

## 前提与限制

- **Steam 必须在运行**（托盘也算）。Steam 没启动时 `-applaunch` 的命令被丢弃，表现是只把 Steam 主窗口拉到前台。
- **游戏要先关着**。QL 已经在跑时，Steam 一般只切窗口，参数丢弃。
- **地图必须是本地已有的**，否则游戏退回主菜单而不是报错。
- 落地走的是自动入队，跳过 `JOIN MATCH` 的选枪界面，出生装备是默认那套。
- **竞速（race）0 个 bot 也照跑**：计时器不看准备状态，孤身停在准备阶段就能单人计时，只是不进正式比赛；要对手往上加，bot 计入准备人数。
- **能不能跑一个模式由 BSP 实体决定**，不是 arena 标签：竞速要 `race_point`、夺旗/单旗/攻防要旗子、支配要控制点、收割要方尖碑。切到这些模式时后台扫一遍实体段（约 7 秒，之后走缓存），只列真能跑的图。
- 部分 cvar 带 archived 标记，会写回 `qzconfig.cfg`、跨次启动生效；工具在两个分支里显式给值避免互相污染，历史残留要手动清一次，见 `docs/02`。
- 玩法 cvar 会被模式工厂覆盖，所以工具把那一块写两遍（`+map` 前后各一次）；自己往「附加参数」里填的东西排在最后，能压过内置的。
- 找不到 Quake Live 目录时，地图列表回落到内置清单，且没有预览图。
- **无边框窗口依赖 `powershell.exe`**：启动时由它摘掉系统标题栏，摘完才把窗口从屏幕外挪回来，所以看不到标题栏闪现，代价是约 0.6s 空白。PowerShell 被策略挡住时窗口退回原生标题栏 + 默认尺寸，功能不受影响。
- 窗口固定 820×548，不自适应系统缩放；高 DPI 下按系统位图缩放。
- **任务栏按钮永远是 mshta 的文档图标**：HTA 的按钮由资源管理器按类型画，`icon=` 与运行时 `WM_SETICON` 都改不动它（只影响 Alt+Tab 走的窗口图标）。徽标落在桌面快捷方式上——`quick-quake.ico` 与 `.lnk` 一起生成，删了下次生成会重建。

## 文件写在哪

**`.hta` 同目录**（跟着工具走）：

| 文件 | 内容 |
| --- | --- |
| `QL <模式缩写> <地图>.lnk` | 生成的快捷方式，`Arguments` 就是整条命令行 |
| `quick-quake.fav.txt` | 收藏的地图名，一行一个 |
| `quick-quake.ico` | 徽标图标；第一次点生成快捷方式时落盘，`.lnk` 的 `IconLocation` 指向它 |

**`%TEMP%\quick-quake\`**（缓存，删掉即可重建）：

| 文件 | 谁写 | 内容 |
| --- | --- | --- |
| `scan.cache.txt` | 扫描助手 | 包清单 + bsp 列表，带包路径 / 字节数 / 时间戳 |
| `scan.prog` / `scan.done` | 扫描助手 | 进度、完成标志（HTA 只轮询这两个） |
| `ent.cache.txt` / `ent.done` | 实体扫描 | 每张图的实体标记 `r c d o m` |
| `th\*.jpg` | 抽图助手 | 预览图；先写 `.part` 再改名，避免读到半截图 |
| `paklist.txt`、`*.ps1`、`qqwin.done`、`diag.txt` | HTA | 传给助手的输入、当次生成的助手脚本、窗口就绪标志、排障日志 |

助手脚本每次运行都覆盖写入这几个固定文件名，不会在别处留副本。

## 目录结构

```
quick-quake/
├── quick-quake.hta         # 工具本体，单文件，无依赖
├── README.md               # 本文件：入口
├── CHANGELOG.md            # 逐版本变更 + 顶部版本索引
├── tools/
│   ├── bump.sh             # 改版本号：只改 HTA 里两处，界面从它读
│   ├── test-args.js        # 参数回归：12 模式 × 3 变体 + 边界，node 直接跑
│   └── test-dom.js         # 静态自检：id / onclick / 版本号 / 启动通道 / 结构平衡
└── docs/
    ├── 00-索引.md           # 文档地图、术语表、文件位置、改哪里
    ├── 01-参数参考.md       # 每条 cvar 的作用、默认值、是否 archived
    ├── 02-排障.md           # 按现象查原因
    ├── 03-引擎机制.md       # 赛前阶段、archived、启动通道、地图枚举、无边框窗口
    ├── 04-文案对照.md       # 界面每个字的出处：位置 / 意义 / 中文 / 英文
    └── images/             # ui.png / ui-lg.png / ui-grid.png / ui-advanced.png / ui-about.png
```

## 自测与发版

```bash
node tools/test-args.js
# 模式 12: ffa duel tdm ca ctf oneflag ft dom har ad rr race
# ALL PASS（12 模式 × 3 变体 + 边界）

node tools/test-dom.js
# ALL PASS（id / 处理函数 / 版本号 / 启动通道 / 结构平衡）
```

脚本从 `quick-quake.hta` 里直接抽 `MODES` / `BOT_NAMES` / `buildArgs` 来跑，不复制一份逻辑，改了拼参代码它会立刻报错。`test-args.js` 只覆盖「参数拼得对不对」，`test-dom.js` 只覆盖「界面与脚本接得上」，进游戏能不能开打是另一回事——落地那条尾巴是靠实机截图逐条确认的，见 `CHANGELOG` 1.2.1 的表格。

发版：

```bash
tools/bump.sh 1.3.12                       # 改 version 与 var VERSION 两处
# 手写 CHANGELOG 一节 + 索引一行，然后
git add -A && git commit -m '1.3.12: …' && git tag v1.3.12
git archive --format=zip --prefix=quick-quake/ v1.3.12 -o quick-quake-1.3.12.zip
```

标题栏里的版本号读的是 `var VERSION`，`bump.sh` 一次改完两处，别手写第二份。

## 环境

- Windows（HTA 由系统自带的 `mshta.exe` 宿主，不需要额外运行时）
- JScript/ES5，刻意避开 `let`、flex `gap` 等新特性，并加 `<meta http-equiv="X-UA-Compatible" content="IE=edge">` 摆脱 HTA 默认的 IE7 模式
- 无边框窗口用 `powershell.exe` 启动后调 Win32（`SetWindowLong` / `SetWindowPos` / `ShowWindow`）
- 文件为 UTF-8 带 BOM、LF 换行
- 单文件零依赖；仓库里除 HTA 之外只有文档、自测脚本和三张截图
