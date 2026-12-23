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
"C:\Program Files (x86)\Steam\steam.exe" -applaunch 282440 +set bot_enable 1 ... +map campgrounds ffa +addbot keel 3 F +wait 120 +team F +wait 180 +team F
```

工具只做一件事：把界面上的选择拼成这一条命令行，写进 `.lnk` 的 `Arguments` 字段，或者直接 `Run` 出去。

末尾那组 `+wait … +team …` 是让玩家自动落地用的：`+map` 一执行就返回，客户端这时还没连上，`team` 发早了是空转，人会停在 `JOIN MATCH` 那一屏。`wait` 按帧计，延后到连上再入队；写两段是为了覆盖冷启动。组队模式下这里填的是人少的那一队，非组队填 `F`。

## 快速开始

1. 双击 `quick-quake.hta`
2. 左栏选模式、定 bot 与难度；中栏点地图（可以先在输入框里筛）
3. 点 `GENERATE` 生成快捷方式，或 `LAUNCH` 直接开打

Steam 路径默认取 `C:\Program Files (x86)\Steam\steam.exe`，不对再去 `ADVANCED` 里改。

## 界面

**左栏**

| 控件 | 说明 |
| --- | --- |
| MODE | 12 个模式全列，下拉是自己画的（原生 `select` 的弹层是 Windows 白底，改不动）；INSTAGIB 挂在它下面，属于模式变体 |
| BOTS | 决斗锁 1，竞速最少 1 |
| SKILL | 1 I Can Win / 2 Bring It On / 3 Hurt Me Plenty / 4 Hardcore / 5 Nightmare |
| INSTAGIB | Rail + Gauntlet，一枪死；与模式正交，组队模式下同样生效 |

滚动条同理：文档模式 11 里 `scrollbar-*-color` 已经失效，列表用 `overflow:hidden` 加一条自绘滑块，滚轮、拖滑块、点空白翻页都能用。

**中栏 MAPS**

- 列表来自**本机真实枚举**：扫 `baseq3/*.pk3` 里的 `maps/*.bsp`，装了多少张就是多少张
- 扫描跑在独立的隐藏 `powershell.exe` 里（`ZipArchive` 只读中央目录），HTA 从不碰 pk3，只读结果文件：首屏先出界面，进度条跟着走，列表完成后一次性贴上
- 启动先读上次的扫描缓存（按每个包的路径 + 字节数 + 修改时间校验），对得上就毫秒级出全表
- 缩略图取自 pk3 的 `levelshots/`，即进图载入画面那张；JPG/PNG 直接显示，TGA/DDS 留占位块。冷扫描结束后自动在后台补一轮，也可手按 `THUMBS`
- 顶部输入框即时筛选，空格分隔多词，例如 `blood ca`
- 列表按当前模式过滤：模式标签取自 `scripts/*.arena`，竞速/夺旗/单旗/支配/收割/攻防按 BSP 实体判定（见 `docs/03`）。`ALL` 只对手上没判据的模式有效
- 输入的名字没有精确命中时，列表末尾会多出「USE AS MAP」一行，可以直接拿它当图名
- 本机实测（`baseq3` 两个包，其中 `pak00.pk3` 单包 917MB）：冷扫描 0.8s 得 149 图 / 174 预览；暖启动 616ms 出全表；缩略图 155 张 5s 内铺完

**右栏**

- `GENERATE` 生成 `.lnk`（固定在本工具同目录），`LAUNCH` 直接启动，两个按钮同权重
- 下面是选中地图的大图 + `FFA · 5 BOTS · SKILL 4` 一行摘要
- `ADVANCED` 抽屉：快捷方式名、Steam 路径、EXTRA 参数、完整命令行与复制、扫描统计、`THUMBS` / `RESCAN`、`ALL`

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
- 落地走的是自动入队，跳过 `JOIN MATCH` 的选枪界面，出生装备是默认那套。
- **竞速（race）要 ≥2 人才开计时**，所以 bot 至少 1 个；单人来只会停在准备态。bot 计入准备人数，按 F3 即开跑。
- **能不能跑一个模式由 BSP 实体决定**，不是 arena 标签：竞速要 `race_point`、夺旗/单旗/攻防要旗子、支配要控制点、收割要方尖碑。切到这些模式时后台扫一遍实体段（约 7 秒，之后走缓存），只列真能跑的图。
- 部分 cvar 带 archived 标记，会写回配置、跨次启动生效；工具在两个分支里显式给值避免互相污染，历史残留要手动清一次，见排障文档。
- 第一次启动要扫一遍 `baseq3` 下的 pk3（GB 级），0.8s 左右，之后走缓存毫秒级；缓存位置见排障文档。
- 找不到 Quake Live 目录时，地图列表回落到内置清单，且没有预览图。

## 目录结构

```
quick-quake/
├── quick-quake.hta         # 工具本体，单文件，无依赖
├── README.md
├── CHANGELOG.md
├── tools/
│   ├── bump.sh             # 改版本号：只改 HTA 里两处，界面从它读
│   ├── test-args.js        # 参数回归：12 模式 × insta，node 直接跑
│   └── test-dom.js         # 静态自检：id / onclick / 版本号 / 启动通道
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

node tools/test-dom.js
# ALL PASS（id / 处理函数 / 版本号 / 启动通道）
```

脚本从 `quick-quake.hta` 里直接抽 `MODES` / `BOT_NAMES` / `buildArgs` 来跑，不复制一份逻辑，改了拼参代码它会立刻报错。`test-args.js` 只覆盖「参数拼得对不对」，`test-dom.js` 只覆盖「界面与脚本接得上」，进游戏能不能开打是另一回事——落地这条尾巴是靠实机截图逐条确认的，见 CHANGELOG 1.2.1 的表格。

## 发版

```bash
tools/bump.sh 1.2.0                       # 改 version 与 var VERSION
# 手写 CHANGELOG 一节，然后
git add -A && git commit -m '1.2.0: …' && git tag v1.2.0
git archive v1.2.0 -o quick-quake-1.2.0.zip
```

界面右上角 `v1.2.0 · APPID 282440` 读的就是 `var VERSION`，别在两处各写一遍。

## 环境

- Windows（HTA 由系统自带的 `mshta.exe` 宿主，不需要额外运行时）
- JScript/ES5，刻意避开 `let`、`gap` 等新特性，并加 `<meta http-equiv="X-UA-Compatible" content="IE=edge">` 摆脱 HTA 默认的 IE7 模式
- 文件为 UTF-8 带 BOM
