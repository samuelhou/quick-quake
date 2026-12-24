# 开发说明

给改代码的人（和 Agent）看：这堆东西是怎么搭起来的、改哪、怎么验、怎么发。用户向的说明在 `README.md`，机制考据在 `docs/03`，文案口径在 `docs/04`。

## 形态与硬约束

- **一个文件**：`quick-quake.hta` 就是全部程序（HTML + CSS + JScript + 内嵌 base64 徽标），零依赖、零安装。加功能不许拆文件、不许引第三方库
- **宿主**：系统自带 `mshta.exe`（IE 的 MSHTML）。JScript 按 **ES5** 写，不用 `let` / 箭头函数 / flex `gap` 等新特性；`<meta http-equiv="X-UA-Compatible" content="IE=edge">` 把文档模式从 IE7 拉到 11
- **编码铁律**：UTF-8 **带 BOM** + **LF**。写盘时 Python 用 `io.open(p,'w',encoding='utf-8-sig',newline='\n')`，PowerShell 用 `[IO.File]::WriteAllText($f,$t,(New-Object Text.UTF8Encoding($true)))`。带 CR 或丢 BOM 会直接让 `<hta:application>` 失效或中文乱码
- **`<hta:application>` 必须是 `<head>` 的第一个元素**，前面放 `<meta>` 会让整块被忽略（1.3.10 修过）

## 文件里的分区

| 段 | 大致行号 | 内容 |
| --- | --- | --- |
| `<hta:application>` | 23 | `applicationname` / `icon` / `border=none` / `caption=no` / `version` |
| `<style>` | 30–490 | 顶部注释是**六级字号**定义；之后按区块排（标题栏 / 主体 / 覆盖层 / 自绘控件） |
| HTML 骨架 | 492–700 | `#frame` → `#tbar` → `#body`（`#cL` 地图栏 / `#cR` 配置栏）→ `#adv` / `#abt` 两个覆盖层 |
| JScript | 700–末 | 常量表（`MODES` / `BOT_NAMES` / `SKILL_LABEL` / `VERSION`）→ UI 绑定 → 拼参 → 扫描 → 窗口控制 |

关键函数与行号的对照表见 `docs/00-索引.md` 的「改哪里」；改之前先看那张表，别按名字猜。

## 一次点击发生了什么

1. `init()` 读缓存（`%TEMP%\quick-quake\scan.cache.txt`），对得上就毫秒级出全表，否则起一个隐藏 `powershell.exe` 扫 pk3 的中央目录，HTA 只轮询进度文件
2. 选模式 → `onModeChange()` 套模式默认值、`modeHint()` 出分队/机制提示；选变体 → 重算 chip 与注释
3. `buildArgs()` 把选择拼成整条命令行（规则见下节）
4. `生成快捷方式` 写 `.lnk`（`WScript.Shell`）＋ 落 `quick-quake.ico`；`立即启动` 直接 `Run`

窗口的摘边框、显形、最小化由 `powershell.exe` + Win32 完成（`SetWindowLong` / `SetWindowPos` / `ShowWindow`），机制与被证伪的旧方案见 `docs/03`。

## 拼参规则（最硬的一段）

- 玩法参数夹着 `+map` **写两遍**：`+map` 之前只写载图那一刻就生效的几条，`+map` 之后整块再写一遍。因为 `+map <图> <模式>` 会套用该模式工厂块，工厂里的 cvar 优先级高于命令行里更早的 `+set`
- `+map` 前的那一遍由两个白名单控制：`PRE_KEEP`（五条 cvar 名）与 `PRE_ITEM`（LG 的六个物品总闸）。筛选靠 `blk[b0].split(" ")[1]` 取 cvar 名——下标写成 `[2]` 会取到值而不是名字，1.3.14 为此挂过 60 项测试
- **`.lnk` 的 `Arguments` 上限 1023 字符**，这是整个项目最紧的约束：新增参数先量最坏情况（12 模式 × 3 变体 × 15 bot），超了就得想办法瘦身。当前最坏 983（`ft/lg`）
- 自己往「附加参数」里填的东西排在最后，能压过内置的一切
- bot 名字按 `BOT_ORDER` 取（高级设置里拖出来的顺序），`o.order` 缺省时回落 `BOT_NAMES`，所以 `tools/test-args.js` 不传 `order` 就走回落分支，12×3 用例不用改。顺序落盘在 `quick-quake.bots.txt`，读写是 `loadBots()` / `saveBots()`，规则跟收藏一致（工具同目录，写不了退 `%TEMP%`）

## UI 约定

六级字号写在 `<style>` 顶部注释里，新增文字必须挂到其中一级：`display 15` / `title 13` / `body 11.5` / `label 10.5` / `meta 9.5` / `en 8`。等宽（Consolas）只给数据看：地图名、路径、计数、命令行。

- 配色：底 `#080b10` / `#0a0f15`，主色橙 `#ff7a1a`，正文 `#e8f2fa`，说明级 `#5c7691` / `#41566b`
- 全局禁斜体；英文小标一律大写、1px 字距、8px
- 右栏内容区左右边界固定 `316` / `807`，标签到控件 4px，控件高 30，行距 8px（`docs/04` 第 8 节有实测表）
- 文案先改 `docs/04` 再改代码；一个东西只有一个名字
- 输入框按「自动值 / 手填值」分两档色：判据是内容与自动算出的值是否一致，不是有没有敲过键
- 滚轮谁吃由 `sbTake(k, up)` 判：本容器没得滚（`scrollHeight <= clientHeight+2`）或已经顶到边还要往外滚，就 `return true` 不 `cancelBubble`，让 `mousewheel` 冒泡给外层（命令行框 → 高级设置整页）；只有真能滚才吃下这一下
- 拖滑块：`sbDown()` 置 `SB.thumbHit`，松手后 IE 还会往轨道补一个 `click`，`sbPage()` 见到这个标记直接吞掉（否则松手就跳 0.9 屏）；位移换算走 `dragScroll(base, dy, vh, ch)`，先把位移夹在 `[0, ch-vh]` 里，指针甩出轨道再拖回来不会落后一截
- 地图标记 1.4.13 起不上屏：`rowHtml()` 和右栏标题都不再输出图标，`.mtag` 只剩 `AS-IS` 行与空态行在用。实体位（`ENT[n]` 七个）只由 BSP 决定，只喂 `modeOk()`。行 `title` 走 `realModes()`：遍历 `MODES` 调 `modeOk()`，跟筛选同一判据，不再读 `.arena` 的 `type`（149 张里只有 19 张带 `.arena`，声明还常缺项）
- 实体位与模式一一对应，别再用「一族模式共用旗」的近似：`m`=死斗出生点（`info_player_deathmatch` 或 `info_player_start`，后者在非单机模式下被引擎改名成前者）、`r`=`race_point`、`c`=红蓝双旗、`n`=中立旗、`p`=红蓝两侧出生点、`d`=控制点、`o`=方尖碑。`ad` 认 `p`（31 张 A&D 图根本没有旗），`oneflag` 认 `n`。位只在 `"classname"` 的取值里查，不拿整段实体文本做子串匹配（`elder` 曾被 `obelisk` 误命中）
- 实体缓存头是 `#ent4`，位集合改了就把它升一版，旧缓存会自然失效重扫
- `ENT`/`RACEMAP` 必须在**首次 `renderList()` 之前**就绪（`finishScan()` 里 `ensureEntData()` 放在 `autoPick()` 前）。走缓存时 `entPoll()` 不会再跑来重渲染，晚一步就是整列没有标记
- 窗口尺寸只有一个常量 `WIN_W/WIN_H`（820×548），从头到尾不变。高级设置不借窗口高度：`#adv` 用 `top:40px; bottom:8px` 夹在当前视口里（上让出 40px 标题栏，下留 8），装不下的部分走 `#advScroll` 自绘滑块。`#advBg`/`#adv` 在 `#frame` 外面按视口定位，塞回 `#frame` 里会跟着主界面的固定高度走

## 自测

```bash
node tools/test-args.js
# 模式 12: ffa duel tdm ca ctf oneflag ft dom har ad rr race
# ALL PASS（12 模式 × 3 变体 + 边界）

node tools/test-dom.js
# 元素 id: 84 个，JS 引用 47 个，onclick 处理函数 29 个，函数定义 160 个
# ALL PASS（id / 处理函数 / 版本号 / 启动通道 / 结构平衡 / 关于面板作者不单列 / 显形流程）
```

两个脚本都**直接从 `quick-quake.hta` 里抽源码**跑（`MODES` / `BOT_NAMES` / `buildArgs` / 正则数 id），不复制一份逻辑——改了拼参代码或删了元素，它们立刻报错。`test-dom.js` 里的 id / onclick / 函数个数是**当前快照**，增删元素后要同步改这三个数字，否则脚本会先失败在计数上。

不覆盖的部分：进游戏能不能开打、窗口显形有没有白帧、`.lnk` 双击是否真起游戏。这三件靠实机确认，做法见下节。

## 调试手法

- **探针**：把 HTA 读成字符串，在 `</body>` 前插一段 `setTimeout(function(){ ... },2600)`，写进 `%TEMP%\pr.hta` 再用 `mshta` 跑。窗口的 DOM 事件没法用合成鼠标触发，只能靠注入调用（`openAdv()` / `openAbout()` / `setVar("lg")`），要留证据就用 `ActiveXObject("Scripting.FileSystemObject")` 写日志
- **截图**：`PrintWindow(hwnd, hdc, 2)`（`PW_RENDERFULLCONTENT`）画进 `Bitmap` 再存 PNG。`CopyFromScreen` 抓到的是前台别的窗口；`PrintWindow` 会强制渲染，不能拿来判断「画完没有」
- **缓存**：`%TEMP%\quick-quake\` 下的 `scan.cache.txt`、`ent.cache.txt`、`th\*.jpg`、`diag.txt` 都可以直接删，删了下次重建。`diag.txt` 是排障日志，出问题时先看它

## 发版

```bash
bash tools/bump.sh 1.3.18     # 只改 <hta:application version> 与 var VERSION 两处
node tools/test-args.js && node tools/test-dom.js
git add -A && git -c user.name=<name> -c user.email=<mail> commit -m '1.3.18: …'
git tag v1.3.18
git archive --format=zip --prefix=quick-quake/ v1.3.18 -o quick-quake-1.3.18.zip
```

版本号只有两处、都由 `bump.sh` 改，界面右上角读的是 `var VERSION`。发版还得手动补：`CHANGELOG` 顶部索引一行 + 新一节、`README` 与 `README.en.md` 各自的状态行、`docs/00-索引.md` 的「当前版本」、界面有改动时重抓 `docs/images/` 下的截图。上一版的 zip 归档到 `历史版本/`。

`*.zip` 在 `.gitignore` 里，仓库只放源码；发布包走 GitHub Releases：

```bash
git push origin main && git push --tags
gh release create v1.3.18 quick-quake-1.3.18.zip --title v1.3.18 --notes-from-tag
```

Releases 的附件才是用户下载的东西，`README` 的下载链接指向 `releases/latest`。

## 目录

```
quick-quake/
├── quick-quake.hta       # 工具本体，单文件，无依赖
├── README.md             # 用户向入口（中文）
├── README.en.md          # 同一份的英文版
├── .gitattributes        # 强制 LF；.hta 不做换行转换
├── CHANGELOG.md          # 逐版本变更 + 顶部索引
├── LICENSE
├── THIRD-PARTY-NOTICES.md
├── CONTRIBUTING.md
├── DEVELOPMENT.md        # 本文件
├── tools/
│   ├── bump.sh           # 改版本号（两处）
│   ├── test-args.js      # 参数回归：12 模式 × 3 变体 + 边界
│   └── test-dom.js       # 静态自检：id / onclick / 版本号 / 启动通道 / 结构平衡
└── docs/
    ├── 00-索引.md         # 文档地图、术语表、改哪里
    ├── 01-参数参考.md     # 每条 cvar 的作用、默认值、是否 archived
    ├── 02-排障.md         # 按现象查原因
    ├── 03-引擎机制.md     # 赛前阶段、工厂块、启动通道、窗口与扫描
    ├── 04-文案对照.md     # 界面每个字的出处
    └── images/           # ui.png / ui-lg.png / ui-grid.png / ui-advanced.png / ui-about.png
```
