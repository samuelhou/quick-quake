# 变更记录

## 1.4.18 — bot 名单补齐 33 个，玩法块统一改裸写

有人反馈他常遇到的那个 bot 不在工具的名单里。查下去发现名单少了 6 个人、多了一个不存在的人；补齐名单又挤爆了字符预算，于是把三个变体的玩法块都改成裸 cvar 写法，顺手删掉两条根本没有对应 cvar 的死参数。

### 名单

- 名单的真身是 `pak00.pk3` 里的 `scripts/bots.txt`——引擎加载角色就读它，34 条。对照下来，工具少了 `Daemia`、`Demona`、`Hossman`、`James`、`Patriot`、`Stripe` 六个。反馈里说的「deamona」大概率是 `Demona`：它复用 `major/red` 的皮肤和 Major 的 AI 文件，在游戏里看着像 Major 换了身红衣服，但确实是独立的一条。
- 反过来，`cadaver` 从 1.4.0 就在名单里，QL 根本没有这个人：`bots.txt` 没有它，`botfiles/bots/` 也没有 `cadaver_c.c`。它是 Q3 的角色，删掉。
- `Trainer` 仍然不进名单：练习关的假人，`funname` 写的是 `^1Crash`，列出来等于第二个 Crash。
- 顺序也照 `bots.txt` 的原顺序重排，`anarki` 开头、`xaero` 结尾。原先那份顺序是无序的 28 个，跟代码注释里「按官方名单顺序」的说法对不上；顺带让缺的名字能落在原位，而不是全被甩到队尾。
- 老用户磁盘上的 `quick-quake.bots.txt` 不会被改写：读取时按文件顺序保留已有名字，缺的按新名单补在末尾。点「默认顺序」才会回到 33 个的官方排法。

### 玩法块改裸写

名字从 28 涨到 33，满员 15 bot 的名字部分多出 3 个字符，`.lnk` 的 1023 上限一下就贴脸了：

| 组合（15 bot，`ft/lg`） | 1.4.17 | 1.4.18 名单刚补完时 |
| --- | --- | --- |
| `aerowalk` | 1019 | 1022 |
| `campgrounds` | 1022 | **1025** |
| 最长名字全排队首 + `campgrounds` | 1024 | **1034** |

1.4.17 只在 `INSTAGIB` 上用过的那招（`+map` 之后把 `+set X Y` 写成 `+X Y`，每条省 4 个字符）现在三个变体都用了，`DEFAULT` / `LG DUEL` 也一并省下。

### 删掉两条死参数

`g_enableMachinegun` 和 `g_allWeapons` 在裸写之后，控制台直接回 `Unknown command`——三份游戏库里都没有这两个名字，QL 根本没有这两个 cvar。此前它们用 `+set` 写，`set` 会把名字建成一个空壳 cvar，所以既不报错也不生效，等于白摆两条参数。

现在直接删干净：`LG DUEL` 与 `INSTAGIB` 各去掉 2 条、`DEFAULT` 去掉 1 条，`buildArgs` 里那个为它们开的口子（`KEEP_SET` 白名单）也跟着收拾掉了，三个变体在 `+map` 之后一律裸写、没有例外。省出 47 个字符。LG DUEL 出生只带 LG 靠的是 `g_startingWeapons 33`（1 电锯 + 32 闪电枪），从来跟 `g_enableMachinegun` 无关。

改完的最坏值：默认排法 949（`Arguments` 全长，`ft/lg`，`shiningforces`），最坏排法 958（长图名 + 最长名字全在队首），离 1023 还有 65 个字符。

### 实测

`ffa` / `aerowalk` 两局，把 `+set logfile 1 +set logfile_flush 1` 放在参数最前面，裸读回显全落进 `baseq3\<steamid>\baseq3\qconsole.log`：

```
LG DUEL：g_startingWeapons 33 (默认3)   g_spawnItemWeapons 0 (1)   g_infiniteAmmo 1 (0)
         g_vampiricDamage 1 (0)        g_loadout 0                dmflags 0
         timelimit 0                   fraglimit 30 (50)

INSTAGIB：g_dropCmds 0 (7)              g_spawnArmor 0             dmflags 28 (0)
          g_instagib 1 (0)              g_startingWeapons 65 (3)   timelimit 15 (0)
          g_allowKill 0 (1000)          fraglimit 50               g_overtime 0 (120)
          g_loadout 0                   g_spawnItemWeapons 1       g_infiniteAmmo 0
          g_vampiricDamage 0            bot_challenge 1 (0)        bot_instaGibAimSkill 0.6 (0.4)
```

`g_dropCmds` 7→0、`g_allowKill` 1000→0、`g_overtime` 120→0 这几条最能说明值是真写进去了。顺带确认 `Not logging to disk.` 那个老坑不是 `logfile` 不通，是设晚了：它必须排在 `+map` 之前。

`node tools/test-args.js` 全过：名单六条断言（33 个、无重名、全小写、含 Demona/Daemia、含另四个、不含 cadaver 与 trainer）、三个变体 `+map` 之后一律裸写（无例外）、`+map` 之前仍 `+set`、三个变体都不许再出现 `g_enableMachinegun` / `g_allWeapons`、15 bot 最坏不超 1023。`node tools/test-dom.js` 全过。界面无改动。

## 1.4.17 — Instagib 的 bot 准度按难度走

`INSTAGIB` 下一枪死，但 bot 的瞄准还按原样打折（`bot_instaGibAimSkill` 默认 `0.4`），结果是难度标的越高越像慢靶子。这一版把准度接上难度。

- 引擎里确实有 `bot_instaGibAimSkill`：三份游戏库（`qagamex64.so` / `qagamei386.so` / `qagamex86.dll`）各命中一次，注册表里紧跟默认串 `0.4`，实机读回也是 `default:"0.4"`。
- 映射按难度 1–5 档线性给：`0.2` / `0.4` / `0.6` / `0.8` / `1.0`。斜率 0.2，2 档正好压在引擎默认值上，改到中间档不改变原有手感。
- 难度那排 chip 右侧的注释跟着变：选中 `INSTAGIB` 时不再写 `3 · Hurt Me Plenty`，改写真正落进命令行的 `bot_instaGibAimSkill 0.6`，改难度即刷新；换回其它变体立刻回难度名。键名保持引擎原样的大小写，方便照着搜；值写一位小数，跟命令行里那串字面完全一致。
- **只在 `INSTAGIB` 写**。`LG DUEL` 不受这个 cvar 影响，而它的 Arguments 只剩 4 个字符，写一条就超；其它变体同理不写。不写等于用引擎默认 `0.4`，不需要显式「重置」。
- 为了腾出这 26 个字符，`INSTAGIB` 的玩法块在 `+map` 之后改用裸 cvar 命令（`+g_instagib 1`），15 条各省 4 个字符共 60，最坏值从 1004 落到 970。`LG DUEL` / `DEFAULT` 保持 `+set` 不变——它们不差这点长度，少改一处少一分风险。
- `+map` **之前**那一遍（`PRE_KEEP` 五条）必须是 `+set`，裸写在那里无效：game 模块还没加载，`g_instagib` 这类 cvar 尚未注册，裸写会被当未知命令丢掉。
- 准度那条排在 `+bot_thinktime` 之后、第一条 `+addbot` 之前：bot 出生那一刻就按它走。

- 排障文档补一条实测撞出来的坑：**Steam 会把命令行里所有 `+` 开头的 token 当自己的控制台命令执行**，附加参数里手打 `+quit` 退掉的是 Steam 自己，游戏压根没起来。工具生成的 `+set` / `g_*` / `bot_*` 它都不认识，只在 Steam 日志里刷 `command not found`，不影响透传。

**实测**：本机直接带参数启动 QL，控制台回显落在 `error.log`，四条一次读完——

```
"g_instaGib" is:"1"            default:"0"      ← +g_instagib 1（裸写，+map 之后）
"bot_challenge" is:"1"         default:"0"      ← +bot_challenge 1（1.4.16 的裸写，这次一并验证）
"bot_instaGibAimSkill" is:"0.2" default:"0.4"   ← +bot_instaGibAimSkill 0.2（默认值当场确认）
"timelimit" is:"15"            default:"0"      ← 对照组 +set timelimit 15
```

裸写没有一条报 `Unknown command`，回退路径成立。顺带确认 `bot_challenge` 的引擎默认是 `0`（界面上默认给 `1` 是有意为之）。

`node tools/test-args.js` 12 模式 × 3 变体全过，新增三条结构断言：`+map` 前必须是 `+set`、`+map` 后 `insta` 必须是裸写、`lg` 保持 `+set`；最坏 Arguments 1019 字符（`ft/lg`，15 bot，上限 1023），`insta` 968。`node tools/test-dom.js` 全过。界面无改动。

## 1.4.16 — 高级设置补上两条 bot 属性

高级设置里原来能调 bot 的只有数量和难度，`bot_challenge` 与 `bot_thinktime` 这两个直接决定「bot 有多难缠」的开关没有入口。

- 两条 cvar 并进「Bot 加入顺序」那一栏，各自带子标题，子标题后面直接写 cvar 名：`挑战模式 bot_challenge`、`思考时间 bot_thinktime`。查参数的人不用猜引擎里叫什么，也不用翻文档。
- 挑战模式用两段 `0` / `1` chip，默认 `1`。选中态跟难度、变体同一套实心橙。不写「开 / 关」：`bot_challenge` 在引擎里就是布尔，界面上写数字比写中文字更贴近它本身，也省一次翻译。
- 思考时间是数字框，默认 `100`（引擎默认），钳在 0–1000，右边标 `ms`。`0` 不是「不思考」，是每个服务端帧跑一次 AI——更会闪避、几乎无延迟，也吃 CPU；这条语义只有 `docs/01` 讲，界面不解释。
- 参数写成裸 cvar 命令 `+bot_challenge 1 +bot_thinktime 100`，不用 `+set`。两者等价（控制台本来就这么敲），每条省 4 个字符：`.lnk` 的 Arguments 在 15 bot + LG 时原本只剩 5 字符余量，用 `+set` 会顶到 1025 直接超限。
- 位置在 `+map` 与第一条 `+addbot` 之间，且在用户附加参数之前——bot 出生那一刻就按这两条走，手填的仍然能压过。
- 「恢复默认」一并回 `1` / `100`。这两项跟数量、难度一样不落地，每次开都是默认值。
- 标题从 `bot 加入顺序` 改成 `Bot 加入顺序`，状态栏那句 `bot 已按官方名单重排` 同步成 `Bot`。
- 这两行的子标题不再自成一套样式：改用 `.lb`（跟「Steam 路径」那组同款 10.5px / #6d87a0 / 400），cvar 名并进英文小标的 8px 灰字并大写（`BOT_CHALLENGE` / `BOT_THINKTIME`）。原来 `.bat` 那三条只服务这两行的规则删掉。
- 顺带把栏目标题 `.sec b` 的 `font-weight: 600` 去掉：全面板标题只剩 400 一种字重，层级交给分隔线和位置表达。`.sec` 全文件只有命令行 / 游戏路径 / Bot 加入顺序三处，主界面不受影响。
- 名牌区与两条属性之间补一条 `.hr`；`#botAttr` 的 `margin-top` 归零，`#botChips` 加 `-6px` 下边距抵掉名牌行自带的 6px，使「最后一行名牌 → 分割线」也是 14px。
- 这两行下面留 14px 空白（与 `.hr` 分隔线的 14px 上边距同高，滚到头时净空跟栏间距离一致），不贴着页脚。留白没走 `#advScroll` 的 `padding-bottom`：MSHTML 把下内边距算进 `scrollHeight` 却不给它可滚动范围，滚到头那一段永远滚不出来，改由内容末尾一个 `.advTail` 实块顶出空间。

**实测**：`node tools/test-args.js` 12 模式 × 3 变体全过，最长 Arguments 从 983 变 1019 字符（ft/lg，15 bot，上限 1023）；`node tools/test-dom.js` 全过。`docs/images/ui-advanced.png` 换成 1.4.16 的帧——这张是 820×760 截的：548 的正常窗口下高级设置装不下整栏（内容高 625，可视 418），要滚动才看得到新增的两行。滚到底时最后一排 chip 底边到页脚线实测 14px。

## 1.4.15 — 关于面板加仓库入口

程序里原来没有任何指向源码的出口：用户拿到一个 `.hta`，看不出它从哪来、有没有新版、出问题往哪报。

- 入口是 `GitHub ↗`，挂在 `v1.4.15 by samuelhou` 同一行的尾巴上（`margin-left:12px`）。不铺地址全文——384px 的面板里，一长串 `github.com/...` 单独占一行，只为让人知道「有仓库」，信息密度太低。完整地址放 `title`，悬停可读。
- 用 `<span onclick>` 而不是 `<a href>`：HTA 里点带 `href` 的链接会把当前窗口导航走，整个界面被网页顶掉，只能关掉重开。点击走 `oShell.Run(url, 1, false)`，交给 ShellExecute 用默认浏览器打开。
- 箭头用 `U+2197` 而不是 `U+1F517`（🔗）：后者是非 BMP 字符，在 9.5px 的 MSHTML 里被降级成一个比正文还小、粗细也对不上的墨团，5 倍放大才认得出是小锁链。`U+2197` 走系统字体、笔画完整，而「跳出本程序打开」本来就是它的含义。
- 样式上不给按钮、静息态也不划线：这一行是身份区（名字 / 版本 / 署名 / 仓库），常驻一条线会把眼睛从版本号上拽走。hover 时才出 `text-decoration: underline`——系统链接那种紧贴字形底的下划线，同时字一起转 `#ff7a1a`；`GitHub ↗` 里没有下伸部字母，线不会穿字。

**实测**：探针确认 `oShell` 在关于面板打开时可用（`typeof oShell = object`），`oShell.Run` 派发成立（`Run-rc=0`，副作用文件写出）。URL 那一步是 ShellExecute 的既知行为，没有真的弹浏览器验证。

## 1.4.14 — 行悬停改成实体扫描结果

行 `title` 原来取 `.arena` 里的 `type` 行，问题是这套声明本身就不全：149 张图只有 19 张带 `.arena`，其余没有，有的那 19 张也常只写一两个模式。悬停看到的「能跑什么」跟筛选结果对不上。

- 新增 `realModes(name)`：遍历 `MODES`，逐个 `modeOk(name, m)`，命中的取 `MODES[].ab` 拼成 `FFA · DUEL · … · RACE`。跟列表筛选走同一个函数，不会再自相矛盾。
- 删掉 `tagText()`（原来是查 `TAGS`）。`TAGS` 的解析与 `KNOWN_TAGS` 保留，目前只有 `hasTag()` 在读，等于停用。
- 实体表没就绪时 `realModes()` 返回空串，不给提示——宁可没有，也不说错。

**实测**（注入探针，逐模式核对 `modeOk` 计数与 `modeCount` 是否一致）：

```
FFA 149/149  DUEL 149/149  TDM 149/149  CA 149/149  FT 149/149  RR 149/149
CTF 46/46    1F 43/43      DOM 55/55    HAR 46/46   A&D 76/76   RACE 62/62

aerowalk     → FFA · DUEL · TDM · CA · FT · DOM · RR
arcanecitadel→ FFA · DUEL · TDM · CA · FT · DOM · A&D · RR
arkinholm    → FFA · DUEL · TDM · CA · FT · RR · RACE
basesiege    → 十二个全有
```

`aerowalk` 有 `team_dom_point` 没有 `race_point`，所以 DOM 在、RACE 不在——这种组合按声明永远看不出来。

## 1.4.13 — 撤掉行尾标记

四个图标从 1.4.8 起换过三轮（文字 → `🚩`/`⏱` → `⇄`/`⚐`/`◎`/`⏱`），信息本身没变过：它只是把「这图有哪些实体」重述一遍。列表已经不缺这个信息——筛到某个模式时，剩下的图本来就能跑那个模式。

- 普通行不再输出 `.mtag` 那格，右栏图名旁也不再跟图标；`#mvSub` 元素和它的 CSS 一并删掉。
- `mapMarks()` 删除。`ENT` 七位和 `entBit()` 原样保留，它们才是筛选的依据。
- `.mtag` 保留给 `AS-IS` 行和空态行那句文字，去掉定宽 46px 和 `.mk` 两条规则。
- 图名因此多出 52px 宽（46 定宽 + 6 间距），16 字符的长名不再贴近省略号。
- 行的 `title`（arena 声明的母模式缩写）保留，它原本就是悬停信息。

## 1.4.12 — 四个标记统一颜色

1.4.11 里 `⏱` 单独用 `#ff9d5c`，理由是「竞速是唯一整体换玩法的模式」。但四个标记并排时，一个橙色三个蓝灰，读起来像是两种性质的东西，其实是同一类信息。

- `.mk` 统一 `#6d87a0`，删掉 `.obj` / `.race` 两个着色类和对应的两条 CSS 规则——类名只在有第二个使用者时才值得留。
- 区分只剩字形，`⇄ ⚐ ◎ ⏱` 本身形状互不相似，同色不影响辨认。
- 顺带清掉 `mapMarks()` 里已经无意义的 `class="mk obj"` / `class="mk race"`，四个都只写 `class="mk"`。

## 1.4.11 — 行尾标记按 gametype 分家

1.4.8 的两个图标是「有没有旗 / 有没有 `race_point`」的二分，跟 1.4.9 之后按实体分家的筛选对不上了：`dom` 的 55 张图、`ad` 里那 31 张无旗图，在列表上一片空白。

改成一线一组实体，最多四个并存、顺序固定：

| 标记 | 含义 | 判据 | 张数 | 颜色 |
| --- | --- | --- | --- | --- |
| `⇄` `U+21C4` | 攻防 A&D | 红蓝两侧出生点 `p` | 76 | `#6d87a0` |
| `⚐` `U+2690` | 夺旗族 CTF | 红蓝双旗 `c` | 46 | `#6d87a0` |
| `◎` `U+25CE` | 支配 DOM | 控制点 `d` | 55 | `#6d87a0` |
| `⏱` `U+23F1` | 竞速 RACE | `race_point` `r` | 62 | `#ff9d5c` |

- 三个目标类标记同色，靠字形区分；竞速单独橙色——它是唯一一个整体换玩法的模式。收割的 46 张方尖碑图与双旗的 46 张完全重合，共用 `⚐`。
- 竞速这格从 `RACEMAP` 改读 `ENT[n].r`：`RACEMAP` 是「arena 声明为 RACE」与「有 `race_point`」的并集，而标记只该反映实体。实测两边都是 62 张，没有差异。
- `.mtag` 定宽 27 → 46px。11px 下四个字形量到 `⇄` 10px、`⚐` 8px、`◎` 9px、`⏱` 10px，连间距共 45px；15 张图四个全有，所以按最宽的情况留位，星标仍竖着对齐。
- 每个图标带自己的 `title`（`A&D · 攻防` 等），行 `title` 仍是 arena 声明的母模式。
- 已知取舍：`U+2690` 是空心旗，11px 下只有 1px 描边，放大能认出、原尺寸偏淡；`U+2691` 实心旗同宽更重。按用户指定先用空心。

**实测**（注入探针 + `ent.cache.txt` 复核）：

```
p=76  c=46  d=55  r=62     四个全有 15 张
basesiege=[rcndopm] → ⇄ ⚐ ◎ ⏱
arcanecitadel=[dpm] → ⇄ ◎
arkinholm=[rm]      → ⏱
aerowalk=[dm]       → ◎
ffa 149 · ctf 46 · oneflag 43 · dom 55 · har 46 · ad 76 · race 62
```

## 1.4.10 — 基座模式认 `info_player_start`

1.4.9 把基座模式（ffa / duel / tdm / ca / ft / rr）的判据定成 `info_player_deathmatch`，结果 `satanic` 从所有基座模式里消失，列表变成 148/149。

查到 Q3 源码，`info_player_start` 根本不是另一种出生点：

```c
/*QUAKED info_player_start (1 0 0) ...
equivalent to info_player_deathmatch
*/
void SP_info_player_start( gentity_t *ent ) {
    ent->classname = "info_player_deathmatch";
    SP_info_player_deathmatch( ent );
}
```

引擎在加载阶段就把 classname 改成 `info_player_deathmatch` 再走同一个注册函数，所以它无条件进同一个出生点池，不只是 FFA。`g_client.c` 里 `SelectRandomDeathmatchSpawnPoint()` 也是按 `info_player_deathmatch` 这个名字去找的，改名之后自然能找到。

- `m` 位改成 `info_player_deathmatch` 或 `info_player_start`，基座模式回到 149 张。
- 缓存头 `#ent3` → `#ent4`，旧缓存自动失效。

**实测**（注入探针）：

```
ffa 149  duel 149  tdm 149  ca 149  ft 149  rr 149
ctf 46   oneflag 43   dom 55   har 46   ad 76   race 62
satanic=[m]   leftbehind=[d,m]   elder=[m]   eyetoeye=[c,d,o,m]
```

## 1.4.9 — 按实体重定各模式的筛选判据

上一版只是把行尾标签换成了图标，筛选本身沿用了一套近似判据：夺旗、单旗、攻防共用一个「有旗」位，收割用整段实体文本里的子串 `obelisk`。把 149 张 bsp 的实体段按 `"classname"` 精确统计一遍后，这三处都对不上：

| 模式 | 旧判据 | 旧结果 | 实际前置实体 | 现在 |
| --- | --- | --- | --- | --- |
| 攻防 A&D | 有旗 | 46 | `team_CTF_redplayer` + `blueplayer` | 76 |
| 单旗 1F | 有旗 | 46 | `team_CTF_neutralflag` | 43 |
| 收割 HAR | 子串 `obelisk` | 47 | `team_*obelisk` 三个类名 | 46 |

A&D 那条最要紧：76 张 A&D 图里有 31 张一面旗都没有（`longestyard`、`campgrounds`、`intervention`、`trinity`、`brimstoneabbey`、`theedge`…），它们靠红蓝两侧出生点分攻守，杀光对方也算赢，触旗只是加分。反过来 `eyetoeye` 有旗却没有两侧出生点，只能进 ctf。

- 实体位扩到七个：`m` 死斗出生点、`r` `race_point`、`c` 红蓝双旗、`n` 中立旗、`p` 红蓝两侧出生点、`d` 控制点、`o` 方尖碑；`entBit()` 逐模式返回自己那位。
- 扫描器改成先抓 `"classname" "…"` 的取值再查键，`elder` 的误标消失。
- 每张 bsp 都写一行（位可以为空），`satanic` 因此被认成「连死斗出生点都没有」，不再出现在基座模式里。
- 缓存头 `#ent2` → `#ent3`，旧缓存自动失效重扫（约 7 秒）。

**实测**（注入探针，逐个模式跑 `modeCount()`，149 张图）：

```
ffa 148  duel 148  tdm 148  ca 148  ft 148  rr 148
ctf 46   oneflag 43   dom 55   har 46   ad 76   race 62
ENT=149  RACEMAP=62
leftbehind=[d,m]      longestyard=[d,p,m]   satanic=[]   elder=[m]
```

`leftbehind` 只有蓝队出生点、没有红队，所以不进 A&D；`elder` 只剩死斗出生点，收割列表里少了一张进不去的图。

## 1.4.8 — 行尾标签改成图标

原来行尾写的是 arena 文件声明的「母模式」缩写（`FFA` / `TDM` / `CA`…），只取优先级最高的一个。这套标记有两个问题：一是它按 `type` 行来，而 149 张图里只有 19 张带 `.arena`，其余一片空白；二是它跟筛选对不上——`cure` 标着 `DUEL`，FFA 列表里照样有它，因为筛选只看实体。

换成「这张图多出什么」的两个标记：

- `🚩`（`U+1F6A9`，`#6d87a0`）＝ BSP 里有旗实体 `team_CTF_redflag`，即 ctf / 1F / A&D 能跑
- `⏱`（`U+23F1`，`#ff9d5c`）＝ BSP 里有 `race_point`，即竞速能跑
- 两个可同时出现；都没有就留空。FFA 覆盖全部图，是全集，不标。

字形是实机比过的：11px 下 `U+1F6A9` 是清晰的三角旗，`U+23F1` 是圆圈带柄的秒表；`U+2691`/`U+1F3F2`/`⚐`/`🏳` 要么糊成一团要么太胖，`U+231B` 沙漏虽清楚但语义偏「等待」。

arena 的 `type` 没有浪费：它进了 `.mrow` 与 `#mvSub` 的 `title`，悬停能看到「FFA · DUEL · CA · FT · RR」这类原始声明。`tagText()` 专管这件事，`TAGS` / `KNOWN_TAGS` / 扫描器的 `.arena` 解析全部保留。

**实测**（注入探针，149 行）：

```
列出 149 行：只旗 2，只秒表 18，都有 44，都无 85
ENT=148  RACEMAP=62
```

和实体缓存对得上（`c`=46、`r`=62、交集 44）。另外修掉一个顺序坑：`ensureEntData()` 原来在 `updateInfo()` 之后、`renderList()` 之前的位置上放反了，走缓存时 `entPoll()` 不会再来重画，于是整列标记全空——现在放在 `autoPick()` 之前。

## 1.4.7 — 滚动条拖完松手会跳

地图列表和高级设置的滑块，拖到哪松手就跳到别处。

根因不在拖动换算，在松手后的那次 `click`：`mousedown` 落在滑块上（`sbDown`），`mouseup` 也在滑块上，浏览器照规矩补一个 `click`，它冒泡到轨道（`#mlSb` / `#advSb`）触发 `sbPage()` —— 那就是「点空白翻一屏」，于是松手瞬间 `scrollTop` 被推 0.9 屏。拖动本身是对的，被这段补发的翻页毁掉了。

- `SB` 加 `thumbHit`：`sbDown()` 里置位，`sbPage()` 开头见到就清掉并 `return false`。点滑块不动、拖完松手，两种都不再翻页。
- 顺手把位移换算抽成 `dragScroll(base, dy, vh, ch)`，并把 `base + dy*比例` 夹在 `[0, ch-vh]`：原来指针甩出轨道外再拖回来，滑块会落后一截（`scrollTop` 被浏览器夹住了，但 `SB.drag.top` 没变，位移一直按原始起点累加）。

**实测**（注入探针）：

```
map vh=406 ch=5960 thumb=28 span=378  每像素内容=14.69
  dragScroll(1000,+100)  = 2469   期望 ~2469
  dragScroll(1000,+99999)= 5554   上限 = 5554
  dragScroll(1000,-99999)= 0      下限 = 0
  base 5000 甩到底再拖回 = 0      （夹取按原始 base 算，不累积漂移）
adv vh=418 ch=547 span=99
  dragScroll(0,+10)=13   (+20)=26   (+999)=129  上限=129
拖完的 click: ret=false  1000->1000  thumbHit=false
```

## 1.4.6 — 命令行框吞滚轮

`sbWheel()` 无论容器能不能滚，一律 `cancelBubble = true` + `return false`。光标扫过命令行框（默认 3 bot 时它根本不溢出），滚轮就被吃掉，高级设置整页不动。

- 抽出 `sbTake(k, up)` 判「这一下该不该我吃」：容器 `scrollHeight <= clientHeight + 2`（没得滚）→ 不吃；已经顶到上/下边还要继续往外滚 → 不吃。
- `sbWheel()` 只在 `sbTake()` 为真时才 `cancelBubble` 并改 `scrollTop`；否则直接 `return true`，`mousewheel` 照常冒泡到外层。

**实测**（注入探针读 `sbTake`）：

```
默认 3 bot:  pv vh=120 ch=120 sb=sb off   sbTake(pv,down)=false  sbTake(pv,up)=false
15 bot 顶部:  pv vh=120 ch=142 sb=sb      sbTake(pv,down)=true   sbTake(pv,up)=false
15 bot 底部:  scrollTop=22                sbTake(pv,down)=false  sbTake(pv,up)=true
adv:          vh=418 ch=547               sbTake(adv,down)=true
map:          vh=406 ch=5960              sbTake(map,down)=true
```

不溢出时两个方向都让出去；溢出时框内先滚到底/顶，再交还给整页——嵌套滚动的常规行为。

## 1.4.5 — 命令行框底下那条空档

命令行框到下面那条分隔线是 32px，别的区块都是 14px。多出来的 18px 是 `#lenWarn`（命令超 900 字符才出现的提示）常驻占位：`margin-top 6 + height 12`。

- `#pvWrap` 104 → **122**，把这条空档吃掉，分隔线位置不动。
- `#lenWarn` 去掉写死的 `height: 12px`，加 `#lenWarn:empty { display: none }`：没提示时整行塌掉。真触发超长提示时它会把分隔线往下顶 18px，那是警告该占的位置。

**实测**（同一探针逐块量间距）：`pvWrap` 底 317 → 分隔线顶 331 = **14**，跟 `scan` 底 404 → 分隔线 418 一致；`content=547` 不变，面板 500 / 可视 418 / 需滚 129 全都没动。

## 1.4.4 — 高级设置不再借窗口高度

1.4.2 起高级设置靠「开面板时把窗口临时拉高」腾地方，1.4.3 只是把高度算准。窗口尺寸来回变本身是多余的：面板完全能在 820×548 里贴满，装不下的部分滚。这一版把「长高」整套拆掉。

- `#adv` 改 `top:40px; bottom:8px`：上让出 40px 标题栏（拖窗口、点关于还走那儿），下留 8px。窗口 548 时面板 500、可视 418。
- 删掉 `ADV_H`、`resizeWin()`、`body.advon #frame{height:548px}`、`openAdv()` 里的 `resizeWin(ADV_H)` 与 `className="advon"`、`closeAdv()` 里的 `resizeWin(WIN_H)`、`bootFrame()` 里的 `ADVOPEN ? ADV_H : WIN_H`。窗口从头到尾只有 820×548 一档。
- 1.4.0/1.4.1 的自绘滑块本来就在，内容 547 > 418 自动启用。`closeAdv()` 里那句 `setTimeout(sbAll,0)` 一起删了——面板关掉不再重排，滑块几何由 `openAdv()` 的两遍 `sbAll()` 负责。

**实测**：`outer=820x548 panel=500 cli=418 content=547 need=129 sb=sb thumb=319`；滚到底页脚 `RESET / DONE` 贴窗口下沿，标题栏完整可见。

## 1.4.3 — 高级设置底部那 51px 空白

1.4.2 给面板算出 720 的窗口高，实际底部空了一大条。根因是量法：`advScroll.scrollHeight` 在内容比视口短时返回的是 `clientHeight`，我把它当成内容高（598），于是按 598 + 页眉 34 + 页脚 46 排了 680 的面板。真实内容高要先把面板压矮再读——`a.style.height="380px"; real = s.scrollHeight;`——量出来 **547**。

按 547 重算：面板 = 547 + 34（页眉） + 46（页脚） + 2（边框） = 629，窗口 = 629 + 上下各 20 = 669，取 **680**（富余 11px，留给字体渲染差异）。

**实测**（`ADV_H = 680`）：`outer=680 panel=640 scrollCli=558 真内容=547 富余=11`，`chips` 底边 601、页脚顶 614（中间 13px = 14 内边距 − 1），`advSb=sb off`；关面板仍回 `820×548`。

## 1.4.2 — 高级设置长到不用滚

1.4.0 给高级设置塞进 28 个 bot 名牌后，内容高 595、可视区只有 418，中间那段必须滚。1.4.1 只是把滑块方向修对，「要滚」这件事没解决。

**做法**：高度交给窗口。开面板时 `resizeWin(ADV_H)` 把窗口从 548 长到 720（同宽），`#adv` 改成 `top:20px; bottom:20px` 跟着长；关面板收回 548。主界面用 `body.advon #frame{height:548px}` 锁回原高度——那一屏的行距、基线全是按 548 排的，跟着拉长会整体走形。

- **`#advBg` / `#adv` 从 `#frame` 里搬出来**：两个覆盖层原来嵌在 `#frame` 内部，绝对定位的包含块就是它。锁了 `#frame` 高度后面板只有 548−40=506，反而更矮（现场实测 `advH=506`、`cli=424 / scr=547`，照旧出滚动条）。搬到 `#frame` 外面后按视口定位，实测 `advTop=20 advH=680 cli=598 scr=598 sb=sb off`——滑块整条隐藏。
- **`resizeWin(h)`** 统一换高：屏装得下就不动位置，装不下往上挪；**不动 `WPOS`**，关面板按用户拖过的位置回去。
- **显形流程加保护**：`bootFrame()` 里那次 `resizeTo` 原来无条件写 `WIN_H`，助手慢一点就会把刚拉高的面板拽回 548（探针实测 `afterOpen outer=820x720` → 400ms 后变回 548），改成 `ADVOPEN ? ADV_H : WIN_H`。
- **删掉「附加参数」下面那行** `排在 +map 之后、bot 之前，可压过内置玩法参数`——这条在 `DEVELOPMENT` 拼参规则和 `docs/04` 里都有。注意它**不省高度**：`.c1` 列的 `#nameOut`（`.\QL FFA aerowalk.lnk`）比它高，`g2` 块仍是 64。

**量过的数**：窗口 720 时 `body.clientHeight=720`、`#adv=680`、`#advScroll cli=598`；`closeAdv()` 后 `outer=820x548`、`#frame` 回满、`sbAll()` 重算。

> 尺寸取大了：这一版把「内容高」读成了 `advScroll.scrollHeight`（598），其实那是**视口**——内容比视口短时 `scrollHeight` 就等于 `clientHeight`。真实内容 547，面板 629 就够，多出来 51px 空白。下一版改回 680。

## 版本索引

单日开发，`1.0.0` → `1.4.1` 全部完成于 2026-12-23。下表只列 1.3.x 与 1.4 线（当前形态），骨架期见后文。

| 版本 | 一句话 |
| --- | --- |
| 1.4.15 | 关于面板加仓库入口 `GitHub ↗`（署名同行，hover 才出下划线与主色；`span` + `oShell.Run`，不用 `href`，否则 HTA 会被导航走） |
| 1.4.14 | 行悬停改展示实体扫描出的可用模式（`realModes()` 走 `modeOk()`），删 `tagText()`；`.arena` 声明不再影响显示 |
| 1.4.13 | 列表与右栏不再显示行尾图标，删 `mapMarks()` / `#mvSub` / `.mk`；`ENT` 七位仍只用于筛选 |
| 1.4.12 | 四个行尾标记统一 `#6d87a0`，删掉 `.obj` / `.race` 着色类；竞速不再单独橙色 |
| 1.4.11 | 行尾标记按 gametype 分家：`⇄` 攻防（两侧出生点 76）/`⚐` 夺旗族（双旗 46）/`◎` 支配（控制点 55）/`⏱` 竞速（62），最多四个并存，`.mtag` 定宽 27→46 |
| 1.4.10 | 基座模式的 `m` 位纳入 `info_player_start`（Q3 加载时把它改名成 `info_player_deathmatch`），`satanic` 回到基座模式，列表恢复 149 |
| 1.4.9 | 各模式改认自己的实体：`ad` 用红蓝两侧出生点（46→76 张）、`oneflag` 用中立旗（46→43）、收割改 classname 精确匹配（47→46），缓存头升 `#ent3` |
| 1.4.8 | 行尾「母模式」文字标签换成两个图标：`🚩`＝有旗实体、`⏱`＝有 `race_point`，FFA 不标、可并存；arena 声明降级为悬停 `title` |
| 1.4.7 | 修滚动条拖完松手跳位：`mouseup` 后补发的 `click` 被当成点轨道翻页，加 `SB.thumbHit` 吞掉；拖动位移改 `dragScroll()` 并夹在 `[0, ch-vh]` |
| 1.4.6 | 修命令行框吞滚轮：`sbTake()` 判「没得滚 / 已到边」就把 `mousewheel` 让给外层，不再无条件 `cancelBubble` |
| 1.4.5 | 命令行框加高 18px 吃掉 `#lenWarn` 的常驻占位，框到分隔线回到跟其他区块一致的 14px；提示行改 `:empty` 塌陷 |
| 1.4.4 | 高级设置不再借窗口高度：窗口恒定 820×548，面板 `top:40 / bottom:8` 贴满、超出走自绘滑块；拆掉 `ADV_H`、`resizeWin()`、`body.advon` 整套 |
| 1.4.3 | 修 1.4.2 的尺寸算错：`ADV_H` 720 → 680，去掉面板底部 51px 空白（根因是拿 `scrollHeight` 当内容高，内容比视口短时它等于视口） |
| 1.4.2 | 高级设置不再靠滚：开面板时窗口长到 820×720、主界面锁回 548；删掉「附加参数」下面那行插入位置提示 |
| 1.4.1 | 修 1.4.0 三处：滑块方向反了（滑块原来塞在滚动容器里，跟着内容一起滚）、拖完顺序不刷新命令行、页脚「恢复默认」不管 bot 顺序；牌子下的说明行删掉 |
| 1.4.0 | 高级设置新增「bot 加入顺序」：28 个名牌拖拽排序、存盘、一键回落官方名单；面板因此改成自绘滑块可滚 |
| 1.3.19 | README 按「产品首页」重写：82 → 45 行，去掉逐控件说明、文件清单与九条限制，只留定位 / 能做什么 / 用起来 / 文档索引 / 许可；迁出的内容进 `docs/00` 与 `docs/02` |
| 1.3.18 | 文档分层：`README` 从 226 行压到 82 行（一屏到两屏），新增 `CONTRIBUTING` / `DEVELOPMENT` / `LICENSE` / `THIRD-PARTY-NOTICES` 四份，开发与流程内容从 README 搬出去 |
| 1.3.17 | 「关于」入口从高级设置页脚挪到标题栏左侧整块（徽标＋名字＋版本＋副标，点哪都行）；页脚只剩 `恢复默认 RESET` 与 `完成 DONE`，`RESET` 回到最左；拖窗口用 4px 位移阈值跟点击区分 |
| 1.3.16 | 文档校正：`g_vampiricDamage` 经实机确认生效（不在公开 cvar 表里，但客户端认），去掉三处「待确认」措辞 |
| 1.3.15 | `LG DUEL` 补全地图物品总闸：`g_spawnItemWeapons` 之外还有甲/血/弹药/Quad/可持/符文六个独立开关，一并关 0；只写 `+map` 之前那遍，最坏 Arguments 983 |
| 1.3.14 | 第三个变体 `LG DUEL`：`INSTAGIB` 开关改成 `DEFAULT / LG DUEL / INSTAGIB` 三段 chip，玩法块按变体各写全套；`+map` 前只写载图相关的五条，把最坏 `Arguments` 从 1167 压回 968 |
| 1.3.13 | 显形改成「分层窗口 alpha=1 隐身显示 → `GetUpdateRect` 等 IE 画完 → 拉满 255」，1.3.12 的「屏幕外逼绘制」被证伪；无白帧、无渐显 |
| 1.3.12 | 显形改成「屏幕外定尺寸 + RedrawWindow 逼绘制后搬进视野」，去掉 1.3.11 那套分层淡入；关于第二段去掉「工具」少一次换行 |
| 1.3.11 | 作者并入版本号（`v1.3.11 by samuelhou`）；分层窗口遮住打开时的白帧；确认 `.hta` 本体图标不可改 |
| 1.3.10 | `<hta:application>` 归位到 `<head>` 首位（此前整块被忽略）；关于正文合并为两段、中英同段；徽标做成快捷方式图标 |
| 1.3.9 | 关于正文去「类型」独立行、补英文；主按钮比例 316:168；高级设置行与快捷方式行同层级并加分隔线，箭头并回状态值 |
| 1.3.8 | 标题栏换徽标 logo + 新增「关于」覆盖层（版本 / 作者 samuelhou / 归属声明）；`test-dom` 加 div 与 CSS 括号平衡自检 |
| 1.3.7 | 修：玩法块写在 `+map` 之前，被模式工厂覆盖（TDM 里 instagib 的 bot 按选枪套件拿枪）；改为 `+map` 前后各写一遍 |
| 1.3.6 | 项目与文档整理：README 重写成入口页、新增 `docs/00-索引`、本索引表、修掉文档里与实机不符的三处断言 |
| 1.3.5 | 竞速不再锁 bot 数（0 个 = 准备阶段单人计时） |
| 1.3.4 | 文案再统一 6 处（`SHORTCUT NAME` / `STEAM PATH` / `GAME PATH`）+ 右栏对齐基线 316→807 |
| 1.3.3 | 界面文案按官方口径重写，产出 `docs/04` 对照表 |
| 1.3.2 | 字号收成六级、英文小标单规则、全局禁斜体 |
| 1.3.1 | 七条整改：去启动闪白、删最大化、图标自绘、三档字色、删统计条 |
| 1.3.0 | 按结构稿重做界面：820×548 两栏 + 40px 自绘标题栏 |

骨架期：1.2.x 自绘下拉与滚动条、预览图抽取与缓存、渐进加载；1.1.x 扫描提速、无边框窗口；1.0.0 首个可用版本。

## 1.4.1 — 2026-12-23

1.4.0 发出去当场被抓到三个问题，一起修。

**滑块方向是反的（真 bug，不是手感问题）**

`#advSb` 原来绝对定位在 `#advScroll` 里面。滚动容器里绝对定位的子元素是跟着内容一起滚的，于是拇指的屏幕位置 ≈ `barTop − scrollTop + scrollTop·f`：往下拖，`scrollTop` 涨、整个 bar 往上挪，拇指反而往上走。修法是把滑块挪成滚动容器的兄弟列（`#advWrap` + `#advScroll` + `.sb` 三段式，跟 `#pvWrap` 同一个套路），bar 不再进滚动内容。

实测（注入滚动，读拇指 `style.top`）：`scrollTop 0 → 70` 时拇指 `0px → 54px`，bar 的 `top` 恒为 60 不动。

**拖完顺序，命令行没跟着变**

`bdTo()` 只重画牌子，没重算 `#preview`，于是"待生成的命令行"跟牌子对不上，直到碰一下别的输入框才刷新。现在每次真正换位就 `updatePreview()`，松手时再补一次（落盘 + 刷新）。

**页脚「恢复默认」不管 bot 顺序**

`resetAdv()` 原来只清快捷方式名、附加参数、Steam 路径，点了之后唯一可见变化是命令行被重算——看着像"点了个刷新按钮"。顺序本来就是默认值的一部分，所以抽出 `applyDefaultOrder()`（回官方名单 + 落盘 + 重算命令行），页脚 `恢复默认` 和区块里的 `默认顺序` 都走它；`resetAdv()` 里再补一次 `sbSync("adv")`。

**牌子下那行说明删了**

`拖动名牌排序；本局按这个顺序依次进场，bot 少时只取前面的` 是拿字解释版式：牌子有 `cursor: move`，界面上也只有这一处能拖。顺序的语义留在 `docs/01`。

自测：`test-dom` 85 id / 48 引用 / 28 处理函数 / 157 函数 `ALL PASS`；`test-args` `ALL PASS`，最坏 `Arguments` 仍 983（`ft/lg`，15 bot）。注入坐标验证：拖动后 `#preview` 的 `+addbot` 顺序跟着变；`resetAdv()` 后顺序回 `keel,wrack,visor,klesk…`（28 个）、命令行同步回 `keel`、toast 为「已恢复默认」、面板保持打开。

## 1.4.0 — 2026-12-23

**高级设置多一栏：bot 加入顺序，拖名牌调**

原先名字是写死的：bot 数填 N 就取名单前 N 个，`keel` 永远第一个来。可引擎没有「优先级」这回事，它只有 `+addbot` 的先后——先发的拿走名单前面的名字。能调的本来就只有顺序，功能照这个做。

- 新区块「bot 加入顺序 / `BOT ORDER`」：28 个名牌，位置就是进场顺序，前 N 个正好是本局的前 N 个 bot。
- 拖拽自己算，不用 HTML5 拖放：IE 的 ghost 是半透明截图，落点还得处理 `dragover` / `dropEffect`。指针压在手上那块名牌里时不重排，否则每帧坐标一变就来回抖。
- 顺序存 `quick-quake.bots.txt`（工具同目录，写不了退 `%TEMP%\quick-quake\bots.txt`），一行一个名字；文件里缺的名字按官方名单补在末尾，名单以后改了也不会少人。
- `默认顺序 / DEFAULT` 一键回官方名单顺序。独立按钮，不并进页脚 `恢复默认`——那个清的是「这一局」的自定义（改名、加参数每次都要动），顺序设一次能用很久。
- `buildArgs` 的名字来源改成 `o.order`，没配过回落官方名单，`test-args.js` 的 12×3 用例不受影响。

**连带的界面改动**

这一栏让高级设置比面板高了（内容 565px / 可视 418px），所以它跟地图列表、命令行预览一样改成 `overflow:hidden` + 自绘滑块，`SBS` 补上 `adv` 那条——滚轮处理本来就在 `#advScroll` 上挂着，只是从来没登记过配置，一直空转。`openAdv()` 第一帧量到的 `clientHeight` 还是 0，滑块会被判成 `off`，所以补了第二遍 `sbAll()`。

bot 数与顺序彻底分开：步进器决定来几个，顺序只决定这几个是谁。

自测：`test-dom` 84 id / 48 引用 / 28 处理函数 / 156 函数，`ALL PASS`；`test-args` 12 模式 × 3 变体 `ALL PASS`，最坏 `Arguments` 仍是 983（`ft/lg`，15 bot）；拖拽落点用坐标注入验了四种情形（拖到某块前、拖到最前、拖到末尾、原地不动）。

## 1.3.19 — 2026-12-23

**README 按「产品首页」的标准再收一遍：82 → 45 行**

上一版把 README 拆到 82 行，仍然是「功能清单 + 逐项说明」的写法：四条界面要点、三个变体的表、九条前提与限制、三行文件清单。普通用户读它是为了知道「这是什么、怎么开始」，这些内容读起来是负担。

现在的取舍：

| 原来在 README | 现在 |
| --- | --- |
| 「界面」四条要点（左栏/右栏/标题栏各是什么） | 删。截图已直观表达，控件级别的说明在 `docs/04` |
| 三种变体的表格（各带参数细节） | 收成一行三个方括号短语；参数见 `docs/01` |
| 九条「前提与限制」 | 只留会拦路的两条（Steam 在运行、游戏先关）；`任务栏图标`、`窗口固定 820×548`、`游戏已开只切窗口` 三条进 `docs/02-排障`（任务栏与缩放那两条是新增条目，之前只在 README 里） |
| 「文件写在哪」三行表 | 迁进 `docs/00-索引` 的「文件与缓存」，README 只留一句「快捷方式落在 `.hta` 同目录」 |
| 文档表 11 行 | 收成 6 行：CHANGELOG、docs/01-03、DEVELOPMENT、CONTRIBUTING；`docs/00` 与 `docs/04` 由索引页串起来 |

新增的必要信息：**系统要求**（Windows + Steam 版 Quake Live）与**许可**（保留所有权利 + 非官方声明）——这两项是用户决策需要、前一版反而没写在 README 里。

`quick-quake.hta` 只动了版本号两处，代码零改动；`test-dom` / `test-args` 均 ALL PASS。

## 1.3.18 — 2026-12-23

**文档分层：`README` 不再兼任所有职责**

`README` 之前有 226 行，把用户说明、目录结构、字体层级、拼参长度账、自测与发版全塞在一起，七八屏；普通用户想找「怎么开始」得先滚过三段引擎机制。

现在按读者切：

| 文档 | 服务对象 | 职责 |
| --- | --- | --- |
| `README.md` | 普通用户 | 装与跑、界面、三种变体、前提与限制、文件写在哪、文档地图 |
| `CHANGELOG.md` | 用户、维护者 | 逐版本变更 |
| `LICENSE` | 所有人 | 授权条款（源码公开，未授予再分发） |
| `THIRD-PARTY-NOTICES.md` | 用户、合规审查 | 商标归属、"不分发游戏资源"清单 |
| `CONTRIBUTING.md` | 开发者 | 报告要素、各类改动的门槛、提交与不收的东西 |
| `DEVELOPMENT.md` | 开发者、Agent | 形态与硬约束、文件分区、一次点击的流程、拼参规则、UI 约定、自测、调试手法、发版 |

`README` 226 → 82 行，压到两屏：删掉的是开发者向内容（分区表、字体六级表、拼参两遍写入、目录树、`bump.sh` 流程），搬进 `DEVELOPMENT`；用户向内容一条没少，但把「界面」从两张长表压缩成四条要点（控件细节本来在 `docs/04`，重复第三遍没有意义）。

`docs/00-索引.md` 的「谁该读哪一份」改成覆盖全部七份文件的完整表，并加了第 6 条维护规则：**`README` 一屏到两屏，超过三屏就该拆**。

`LICENSE` 取「保留所有权利」而不是 MIT：允许自己用、允许推荐（给原仓库地址），再分发或商用需要作者同意。要换宽松条款只改这一个文件。

本版 `quick-quake.hta` 只动了 `version` 与 `var VERSION` 两处（`bump.sh`），代码零改动；`test-dom` / `test-args` 均 ALL PASS。

## 1.3.17 — 2026-12-23

**「关于」的入口挪到标题栏**

- 标题栏左侧那一整块有内容的地方——22px 徽标、`QUICK-QUAKE`、版本号、`QUAKE LIVE LAUNCHER` 副标——现在就是入口：`#tbL` 是包住这四者的绝对定位容器（`left:0 top:0`，238×40，`cursor:pointer`，`title="关于 · About"`），点它打开关于覆盖层。四个子元素原来的 `left/top` 不用改，因为容器原点就在窗口原点。
- 高级设置页脚删掉 `关于 ABOUT`，只剩 `恢复默认 RESET` 和 `完成 DONE`。`.aft .ghost` 本来就是 `margin-right:auto`，去掉一个 ghost 之后 `RESET` 自然回到最左，`DONE` 仍在最右，CSS 一行没动。
- 点击与拖窗口的冲突：`#tbL` 上的 `mousedown` 会冒泡给 `#tbar` 的 `tbDown()`，所以按在标题栏左侧照样能拖窗口；`tbHitClick()` 拿松手时的 `screenX/screenY` 跟按下时比，位移超过 4px 一律当拖动，不弹面板。
- hover 只让文字亮一档（`QUICK` → `#fff`、`-QUAKE` → `#ffa55e`、副标 → `#55748f`），不铺色块。40px 通栏里铺一块 238×40 的浅色矩形，边界一眼就是歪的。
- 测试：`test-dom` 81 个 id / 47 个 JS 引用 / 27 个 onclick / 145 个函数，ALL PASS（删了 `#abtBtn`、加了 `#tbL` 与 `tbHitDown`/`tbHitClick`，数量刚好对上）；`test-args` 未受影响，最坏 `Arguments` 仍是 983 字符 @ `ft/lg`。

## 1.3.16 — 2026-12-23

**文档校正：`g_vampiricDamage` 确认生效**

- 1.3.14 / 1.3.15 里挂了「待实机确认」的尾巴：该 cvar 不在公开 cvar 表内（euere 那 1079 条只有按时间回血的 `g_regenHealth`），当时不知道这版客户端认不认。实机确认：生效。
- 代码只是补了注释，参数一个没动。`docs/01` 的默认值列从「未知」改为「未标注」（表里查不到默认≠不存在），`docs/02` 的「打人不回血」从「先确认有没有这个 cvar」改成「先看是不是被额外参数覆盖」。
- 因为 LG DUEL 显式写 `1`，行为不依赖它的默认值，所以这轮没有任何参数取舍变化。

## 1.3.15 — 2026-12-23

**`LG DUEL` 只关了武器，甲和血还在地上**

- 起因：`g_spawnItemWeapons 0` 只管**地图武器实体**。引擎把"刷不刷物品"拆成七个独立开关，默认全是 1：`g_spawnItemWeapons` / `g_spawnItemArmor` / `g_spawnItemHealth` / `g_spawnItemAmmo` / `g_spawnItemPowerup` / `g_spawnItemHoldable` / `g_spawnItemRune`（[euere.eu/ql](https://euere.eu/ql/)、[quakefour.net 控制台手册](http://www.quakefour.net/ql/console_guide.htm) 均可查）。1.3.14 只关了第一个，于是 LG DUEL 进图后地上没枪，但甲、血包、弹药、Quad 全在。
- 现在 LG DUEL 把剩下六个一并写 `0`，进图后除人和地形之外什么都没有：没有甲、没有血包，`g_vampiricDamage 1` 是唯一回血途径。
- **只写一遍**：这六条只在载图那一刻被读，写两遍会把 LG 的最坏 `Arguments` 顶到 1159（15 bot），所以它们不进 `PRE_KEEP`，而是单独一组 `PRE_ITEM`，只压在 `+map` 之前。同理 `LG DUEL` 删掉了 `+set g_instagib 0`——它默认就是 0、不带 archived，纯属占长度。
- **别的变体不写复原值**：这七条都不带 archived 标记，重开游戏自己回 1；每次启动都是新进程，不存在跨变体残留。
- 实测：`test-args` 新增两条断言（LG 必须在 `+map` 前关掉全部六个总闸、其他变体一条都不许出现），12 模式 × 3 变体 ALL PASS，最坏 `Arguments` 983 字符（`ft/lg`，15 bot）。

## 1.3.14 — 2026-12-23

**第三个变体 `LG DUEL`：`INSTAGIB` 开关改成三段变体 chip**

- 模式行右侧原来是一个 `INSTAGIB` 开关，只有开关两态。现在这一格是三个 chip：`DEFAULT` / `LG DUEL` / `INSTAGIB`，上方挂小标题 `变体 VARIANT`，右上角一行注释随选择切换（`一切如旧` / `吸血百分百` / `一击必杀`）。选中态直接复用 Bot 难度的 `.chip.on`（实心橙），两处操作逻辑一样，样式就一样。
- 几何：三段各 77px、总 243px，与右栏其它控件共用 `807` 这条右基线；模式下拉从 375 收到 228（最长文本 `团队死斗 TDM` 实测 76px，加内边距够用）。`无阵营 · 混战` 这类提示靠 `.plabL`（`flex:1`）/ `.plabR`（固定 243px）两格布局落到下拉框右边缘；两格间距 20px——8px 时两组不同层级的小字会读成一句话。
- 玩法块按变体**各写自己完整的一套**，不再"开关 + 补条"：
  - `LG DUEL`：`g_instagib 0` / `g_startingWeapons 33`（电锯 + 闪电枪）/ `g_spawnItemWeapons 0` / `g_enableMachinegun 0` / `g_infiniteAmmo 1` / `g_vampiricDamage 1` / `g_allWeapons 0` / `g_loadout 0` / `dmflags 0` / `timelimit 0` / `fraglimit 30`。地图不做限制。
  - `INSTAGIB`：原 10 条照旧，另补 5 条复原项（`g_spawnItemWeapons 1` / `g_enableMachinegun 1` / `g_infiniteAmmo 0` / `g_vampiricDamage 0` / `g_allWeapons 0`），否则从 LG 切回来会残留"地图一把枪都不刷"。
  - `DEFAULT`：`dmflags 0` / `timelimit 0` / `fraglimit 30` / `g_loadout 1` + `g_instagib 0` / `g_spawnItemWeapons 1` / `g_enableMachinegun 1` / `g_infiniteAmmo 0` / `g_vampiricDamage 0`；**故意不写** `g_startingWeapons`、`g_allWeapons`——它们是 CA 与 TDM 工厂布景的一部分，写死会把工厂块顶掉。
- **`Arguments` 长度撞线**：整块写两遍再加 15 个 bot，`ft/insta` 实测 1167 字符，超过 `.lnk` 的 1023 上限。改成 `+map` 之前只写「载图那一刻就要生效」的五条（`g_instagib` / `g_spawnItemWeapons` / `g_spawnArmor` / `g_startingWeapons` / `g_loadout`，靠 `PRE_KEEP` 白名单从同一份 `blk` 里筛，不另抄一遍值），其余交给 `+map` 之后那一遍；最坏情况 968。
- `.lnk` 默认名插入变体段：`QL LG FFA aerowalk.lnk`、`QL INSTA FFA …`，`DEFAULT` 不插。
- 测试改写：`tools/test-args.js` 从「12 模式 × insta 开关」扩到「12 模式 × 3 变体」，新增四条 —— `+map` 之前不许出现非载图项、`DEFAULT` 不许出现 `g_startingWeapons`/`g_allWeapons`、未知变体退回 `DEFAULT`、最坏 `Arguments` ≤ 1023。`test-dom` 与 `test-args` 均 ALL PASS。三种变体的实机截图见 `docs/images/ui.png`、`docs/images/ui-lg.png`；高级设置与关于面板同步换成 1.3.14 的帧。
- `g_vampiricDamage` 不在 [euere.eu/ql](https://www.euere.eu/ql/) 那 1079 条 cvar 表里（表内只有时间回血的 `g_regenHealth`），但 2026-12-23 实机确认客户端认它、吸血生效（1.3.16 补记）；`g_dropCmds` / `g_allowKill` / `g_overtime` / `g_spawnArmor` 在 `DEFAULT` 分支同样没有复原，属已知取舍。

## 1.3.13 — 2026-12-23

**白帧真正修掉：不在屏幕外画，而是「画完再亮」**

- 上一版判错了。1.3.12 的结论（屏幕外定尺寸 + `RedrawWindow(UPDATENOW)` 逼绘制 + 搬进视野 = 首帧即成品）是**采样方式造成的假象**：`measure.ps1` 5ms 轮询、且首次 `CopyFromScreen` 有几十毫秒预热，正好跳过白帧。换 1ms 轮询 + 进视野后满帧率连拍（无 sleep）后真相是——进视野 1880ms 那帧 `1107/1107` 全白、`mean 240.2`，1901ms 才是完整界面（`1/1107`、`mean 27.9`）。**IE 根本不在屏幕外窗口上绘制**，`RedrawWindow` 也逼不动它。这是同一结论在本任务里第二次被自己推翻（第一次是 1.3.11 把「抓到桌面」当成已修复）。
- 现在的做法（`frame` 阶段）：
  1. 剥 `WS_CAPTION`/`WS_THICKFRAME`/`WS_MAXIMIZEBOX`…；
  2. 加 `WS_EX_LAYERED`，`SetLayeredWindowAttributes(hwnd,0,1,2)` 把 alpha 压到 1——窗口在场、完全透明，没有鬼影；
  3. `SetWindowPos(X,Y,W,H,0x0074)` 直接在终位置显示；
  4. 4ms 轮询 `GetUpdateRect`：先等失效区出现，再等它变空（`WM_PAINT` 已处理），上限 300ms / 600ms；
  5. `SetLayeredWindowAttributes(hwnd,0,255,2)` 拉满，30ms 后设图标、落 `qqwin.done`。
- 分层属性不撤：撤 `WS_EX_LAYERED` 会让窗口重建表面、再闪一次；alpha=255 与普通窗口观感无差。兜底（2 秒没落 `done`）补发 `-Action show` 拉满 alpha，避免留下永远透明的窗口。
- 顺带删掉 1.3.12 的 `qqpaint.tmp` 标记与屏幕外那 100ms 的无谓等待：双击到可见从 1.83s 降到 1.56–1.68s。
- 实测（1ms 轮询 + 满帧率连拍，1107 点/帧，连续 5 次）：进视野首帧都是透过透明窗口看到的桌面（`29/1107`、`mean 13.5`，与桌面基线一致），下一帧（间隔 20–25ms）即完整界面（`1/1107`、`mean 27.9`）。**全程没有一帧白。**

**实测**：`test-dom` 78 id / 47 引用 / 27 onclick / 143 函数 ALL PASS（「显形流程」四条改写为：必须有 `WS_EX_LAYERED`、必须 `alpha=1` 起步、必须 `alpha=255` 拉满、必须用 `GetUpdateRect` 判绘制；并断言不许再出现 `RedrawWindow($hwnd`、不许再出现 `qqpaint.tmp`；两条新断言均做过负向验证）；`test-args` 12 模式 ALL PASS；主界面与关于面板截图见 `docs/images/ui.png`、`docs/images/ui-about.png`。

## 1.3.12 — 2026-12-23

**显形流程重做（分层淡入被否）、关于第二段少一截**

- 1.3.11 用 `WS_EX_LAYERED` + alpha 0→4→255 盖住白帧，实测「没有全白帧」，但用户看到的是**像卡顿的淡入**：窗口先以 alpha=4 挂 220ms（肉眼近乎不可见，实机上是一层很淡的鬼影），再一下跳到 255；而 layered 窗口走 DWM 合成，IE 在这种窗口里画得更慢。数字上「无白帧」成立，观感上不成立——**指标选错了：该测的是「第一帧是不是成品」，不是「有没有白像素」**。
- 现在的做法（没有任何透明度）：
  1. 剥边框后 `SetWindowPos(-32000,-32000,W,H,0x0014)`，在屏幕外先把窗口定成终尺寸；
  2. 等 HTA 落 `%TEMP%\quick-quake\qqpaint.tmp`（`init()` 把首屏 DOM 搭完就写），最多等 1.2s，避免在文档还没解析完时就去逼绘制；
  3. `RedrawWindow(hwnd, 0, 0, RDW_INVALIDATE|RDW_ERASE|RDW_UPDATENOW|RDW_ALLCHILDREN = 0x0185)`，30/60ms 后第二遍——`UPDATENOW` 是同步的，返回即这一屏已画；
  4. `SetWindowPos(X,Y,W,H,0x0074)` 搬进视野。搬进来第一帧就是从窗口表面取出的成品。
- **对照实验（关键）**：只定尺寸、不调 `RedrawWindow`、150ms 后搬进视野，3/3 次首帧同样是成品——说明「屏幕外不排绘制」那句话是错的（1.3.10 的失败是"改尺寸和搬进视野同一帧完成、IE 来不及排版"，不是"屏幕外不画"）。保留 `RedrawWindow` 只是把"画完"从概率变成确定，尤其在慢机器上。
- 实测（同机同法，5ms 轮询 rect，进视野即连拍 820×548，20px 步长数白点，全幅 1107 点）：进视野首帧即 `1/1107` 白、均值 27.9（完整界面），之后各帧不变——没有中间态。显形时刻 1.82–2.03s（1.3.11 为「1.58–1.84s 开始透明、+0.29s 才可见」）。
- 代价：相比 1.3.10 无分层版多约 100ms 的屏幕外等待，但比 1.3.11 的分层方案更快，且没有鬼影段。
- 文案：关于第二段 `非官方工具，与 id Software、Valve 无关；…` → `非官方，与 id Software、Valve 无关；…`，中文由两行收成一行。英文不动。

**实测**：`test-dom` 78 id / 47 引用 / 27 onclick / 143 函数 ALL PASS（新增「显形流程」四条：不许再用 `SetLayeredWindowAttributes`、必须有 `RedrawWindow(...,0x0185)`、必须有 `qqpaint.tmp`、`bootFrame` 必须传 `-Paint`）；`test-args` 12 模式 ALL PASS；连续 3 次启动均由完整界面开场。

## 1.3.11 — 2026-12-23

**作者并入版本号、打开时的白帧、`.hta` 本体图标**

- 关于面板去掉「作者 AUTHOR = samuelhou」整行（连带 `.abtRow` 四条样式），署名直接接在版本号后面同一行：`v1.3.11  by samuelhou`。`#abtVer` 由 `display:block` 改 `inline-block`，`.by` 用 `margin-left:7px`、`#5c7691`、无衬线——`.nm > span` 那层是 Consolas 等宽，不覆盖的话署名会跟着变宽体。字段区至此清零。
- **白帧（本轮真正花时间的部分）**。现象：打开瞬间整屏白一下。实测「窗口一显形那一帧，550,242 的 820×548 采样 1148/1148 全白，下一帧 2/1148」——不是界面渲染慢，是 mshta 先露出了一块**还没画过的窗口表面**。
  - 修法：助手在 frame 阶段给窗口加 `WS_EX_LAYERED`，以 `alpha=0` 就位并显示 → 提到 `alpha=4` 逼 IE 真正开始绘制（`alpha=0` 时窗口按不可见处理，IE 干脆不排绘制，这也是下面第二条失败的原因）→ 220ms 后 `alpha=255` → 撤掉 `WS_EX_LAYERED`。复测：显形前几帧是桌面（19 采样白点），显形第一帧就是完整界面（1/1148），全程没有全白帧。
  - 试过但无效：① `SetClassLongPtr(GCLP_HBRBACKGROUND)` 换窗口类背景刷子——助手是另一个进程，跨进程改不了别人的窗口类，`GetClassLongPtr` 前后都还是旧值；② 先在屏幕外放大到 820×548、等 150ms 再搬进视野——屏幕外的窗口不排绘制，搬进来第一帧照样白（早先的「首帧 2/805」是把「窗口还没出现、抓到的是桌面」当成了已修复，这次用「同点对比启动前后像素」才把它和桌面区分开）。
  - 代价：就位到可见多约 340ms。同机同法测显形时刻：1.3.10 为 1.1–2.0s，本轮 1.9–2.3s。
- **`.hta` 文件本体没有图标可嵌**。它不是 PE，没有资源节；资源管理器按 `.hta` 扩展名关联取 `mshta.exe` 的图标，`icon=` 和 `WM_SETICON` 只作用于进程自己画的窗口与 Alt+Tab。所以「把 logo 内嵌成 HTA 文件图标」在 HTA 形态下无解，能落地的只有 `.lnk` 那条（1.3.10 已把 `quick-quake.ico` 放在快捷方式同目录并指过去）。要文件本体带图标只能改成 `.exe` 包装。

**实测**：`test-dom` 78 id / 47 引用 / 27 onclick / 143 函数 ALL PASS（新增「关于面板不再出现作者行」检查）；`test-args` 12 模式 ALL PASS；打开过程无全白帧；版本号两处 1.3.11 一致。

## 1.3.10 — 2026-12-23

**关于正文降层、`<hta:application>` 归位、徽标图标**

- 关于正文原来四层（正文/声明 × 中/英）：现在每段中文后面紧跟同一段的英文，只留两级明度，1.3.9 引入的 `.abtNote.dim` / `.dim.en` 两条样式删掉。读者不用在四种字色里数谁是谁。
- **`<hta:application>` 一直被整块忽略**。它原在 `<meta http-equiv="X-UA-Compatible">` 与 `<meta charset>` 之后，mshta 直接不解析：`border="none"`、`caption="no"`、`sysmenu="no"`、`singleinstance="yes"`、`minimize/maximizebutton` 全部没生效——无边框一直是靠 `qqwin.ps1` 里 `SetWindowLong` 剥样式撑着的。挪到 `<head>` 第一个子元素后立刻生效，`document.documentMode` 仍是 11，`X-UA-Compatible` 退到第二行不影响渲染。这是本轮唯一称得上根因的发现。
- 图标：`icon=` 只认文件路径，不认 `data:` URI，`%TEMP%` 会展开。ico 由 `ensureIco()` 在进程内用 MSXML + ADODB 解码落盘，不起 `powershell`、不写中间脚本——「内嵌 base64 → 落盘 → 执行」这个形状被本机杀软判成 `SVM:TrojanDownloader/JS.Nemucod.p`，误杀过一个探针。
- **任务栏按钮改不动**：`icon=` 只影响 mshta 自己画的标题栏，而无边框窗口没有标题栏；改成启动时由助手 `WM_SETICON` 设大/小图标（`WM_GETICON` 实测返回真句柄），资源管理器仍按 HTA 类型画 mshta 的文档图标。Alt+Tab 走窗口图标，任务栏不走。
- 于是把徽标放到真能被看见的位置：生成快捷方式时把内存那份 ico 复制成**同目录 `quick-quake.ico`**，`.lnk` 的 `IconLocation` 指向它（原来指向 QL 的 exe）。不依赖 `%TEMP%`，那里会被清。
- `init()` 里 `ensureIco()` 提到 `bootFrame()` 之前，助手起来时 ico 已经在了。
- 踩坑：助手的 `-Icon "<path>"` 经 `WScript.Shell.Run` 传不进去（同一脚本手动跑却正常），改成生成 `qqwin.ps1` 时用 `@ICO@` 占位符直接替换成绝对路径。

**实测**：`test-dom` 78 id / 47 引用 / 27 onclick / 143 函数 ALL PASS；`test-args` 12 模式 ALL PASS；首启 9 秒内 `%TEMP%\quick-quake\launcher.ico` 18838 字节、目录无 `launcher.ps1` 残留；生成的 `.lnk` 读回 `IconLocation=…\quick-quake.ico,0`。

## 1.3.9 — 2026-12-23

**关于正文重排、按钮比例、右栏两行对齐**

- 关于面板去掉 `类型 KIND` 独立行：类型本来就是一句话的前半截，拆成字段反而要多解释一次。现在正文是「Quake Live 本地启动器：……」，后接免责声明；每段下面跟一行英文，中英各一版。
- 英文正文没有走 8px 全大写小标那套——那是标签用的，句子全大写不能读。英文按 meta 级 9.5px、正常大小写、比中文压一档亮度（`#41566b` / `#34475a`）。这是口径 3「句子单语」的一处显式例外，理由写在 `docs/04`。
- 面板高度不再写死 `margin-top:-142px`：正文变长后固定偏移会偏心，改成 `openAbout()` 里按 `offsetHeight` 算一次。
- 两个主按钮 `316 : 168`（原来 `352 : 132`）。橙色仍是 `flex:1` 占主位，但蓝色不再被挤成窄条——「立即启动 LAUNCH」两侧终于有留白。
- 右栏「高级设置」行与「快捷方式」行拉到同一层级：都是 label 级 10.5px / `#6d87a0`，两行之间加一条 `#16202c` 分隔线，组外仍是同色分界。原来一行 11.5px 亮色、一行 10.5px 暗色，看着像两个不相干的东西。
- 行尾箭头 `›` 从独立 span 改成 `.rt` 里的内联元素。**这里踩了一次**：`#advHint` 每次刷新都由 JS 重写 `innerHTML`，原来只在 HTML 里写的箭头，init 一跑就被抹掉了——第一版截图里箭头根本没出现。现在箭头由生成「默认 · DEFAULT」的同一条语句一起给出。

**实测**：`node tools/test-dom.js` → 78 个 id / 47 处 JS 引用 / 27 个 onclick / 141 个函数，ALL PASS；`node tools/test-args.js` → 12 模式 × insta，ALL PASS。三层界面在 820×548 实机走过一遍，截图已换。

## 1.3.8 — 2026-12-23

**logo、关于面板，以及一次结构翻车**

- 标题栏左侧换成 22px 徽标（蓝橙准星），品牌文字右移，版本号跟到品牌右侧。图标是原图去白底、按徽标圆边裁切后内嵌的 base64：22px 用 32×32 锐化版，关于面板用 128×128。HTA 仍是单文件，不引外部图片。
- 高级设置页脚新增 `关于 ABOUT`：384px 覆盖层，内容为 logo + `QUICK-QUAKE` + 版本、`作者 AUTHOR = samuelhou`、`类型 KIND = Quake Live 本地启动器`，以及两条句子（单文件 / 不联网 / 不改游戏文件；地图与预览图取自本机 `pak00.pk3`、不随工具分发；非官方，与 id Software、Valve 无关）。`ESC`、点空白、`关闭` 都能退出；高级设置开着时点关于会先收起高级设置。
- 附加参数那行小字从「插在 `+map` 之前的自定义 cvar」改为「排在 `+map` 之后、bot 之前，可压过内置玩法参数」。1.3.7 已把位置挪到后面，这行提示没跟着改，属于文档滞后。
- `tools/test-dom.js` 增加两项静态检查：`<div` 与 `</div>` 数量相等、`<style>` 内的 `{` 与 `}` 数量相等。

**这次踩的坑**：把面板里的「关于」入口从滚动区挪到页脚时，删行多留了一个 `</div>`，`#advScroll` 被提前闭合，`#adv` 也跟着闭合，`.aft` 整块跑到面板外面——界面表现是「页脚按钮凭空消失」，JS 一行错都不报。补上的两条静态检查就是为这类「结构错位但脚本无异常」准备的。

**实测**：`node tools/test-dom.js` → 78 个 id / 47 处 JS 引用 / 27 个 onclick / 141 个函数，ALL PASS；`node tools/test-args.js` → 12 模式 × insta，ALL PASS。三层界面截图见 `docs/images/ui.png`、`ui-advanced.png`、`ui-about.png`。

## 1.3.7 — 2026-12-23

**修一个参数顺序 bug：玩法 cvar 被模式工厂块覆盖**

症状：TDM 勾 Instagib，bot 手里是机枪/火箭；FFA 正常。

根因不在 insta 参数本身，而在顺序。`+map <图> <模式>` 会套用该模式的工厂块（`pak00.pk3` 的 `scripts/factories.txt`，22 条），id 自己的 `baseq3\server.cfg` 开头就写着「factories can override any cvar」。`tdm` 的工厂带 `g_loadout 1` / `fraglimit 150` / `g_dropCmds 4`，把我们写在 `+map` 前面的值原样盖掉；`g_loadout` 一回到 1，选枪套件就接管了出生装备，`g_startingWeapons 65` 失效。FFA 的工厂只写 `timelimit 15`，所以看不出来。

`condump` 读回实测（同一个 10 条 insta 块，只改位置）：

| cvar | 前（TDM） | 后（TDM） | 前（FFA） |
| --- | --- | --- | --- |
| `g_loadout` | **1** | 0 | 0 |
| `fraglimit` | **150** | 50 | 50 |
| `g_dropCmds` | **4** | 0 | 0 |
| `g_startingWeapons` | 65 | 65 | 65 |

改法：`buildArgs()` 里把玩法块拆成 `blk` 数组，`+map` 前后各展开一遍。前一遍给载入期（`dmflags`、`g_instagib`、`g_spawnArmor` 决定物品刷不刷出来），后一遍压住工厂。`g_freeze` / `g_gametype 9` 仍留在 `+map` 之前（写在后面等于换模式，会重开一局），用户附加参数移到最末，压过内置。

`tools/test-args.js` 相应改断言：玩法块必须落在 `+map` 与第一条 `+addbot` 之间、`g_gametype` 必须在 `+map` 之前、同名 cvar 至多两次且两遍取值一致。

顺手记两条探针经验：客户端 `writeconfig` 不落盘；`logfile 1` 会在载入地图时被关掉（`Not logging to disk.`）。能用的是 `condump <文件名>`，产物在 `baseq3\<文件名>.txt`。

## 1.3.6 — 2026-12-23

**只动文档与项目结构，HTA 除版本号外零改动**

| 文件 | 动作 |
| --- | --- |
| `README.md` | 重写为入口页：加版本状态行与目录、新增「文件写在哪」逐项表、「不做的事」、竞速与实体表的限制条目 |
| `docs/00-索引.md` | 新增：谁读哪份、术语表（准备阶段/热身/实体表/母模式/`AS-IS`/自动值）、改哪里（函数与行号）、文档维护规则 |
| `CHANGELOG.md` | 顶部加版本索引表（1.3.x 一句话 + 骨架期概述） |
| `quick-quake.hta` | 仅 `version=` 与 `var VERSION` 升到 1.3.6 |

顺手修掉三处文档与实机不符的断言：

1. 字体表「用在哪」举例还写着 `FILE NAME` `INSTALL`，1.3.4 已改成 `SHORTCUT NAME` / `GAME PATH`；
2. 「环境」段说助手脚本「每次启动现写，不落盘复用」，实际 `qqwin.ps1`、`scan.ps1`、`ent.ps1`、`thumbs.ps1`、`paklist.txt` 都落在 `%TEMP%\quick-quake\` 并复用同名文件；
3. 缓存清单在 README 里只有一句「删掉即可重建」，现按「谁写 / 内容」列成表（`scan.cache.txt`、`scan.prog`、`scan.done`、`ent.cache.txt`、`ent.done`、`th\*.jpg`、`diag.txt`），并补上「预览图先写 `.part` 再改名」这一点。

版本号跟着动是因为 `git archive` 的包名与 tag 要对得上，方便回溯哪一版是哪份文档。

## 1.3.5 — 2026-12-23

**竞速不再锁 bot 数：0 个就是准备阶段单人计时**

旧版在 `onModeChange()` 里给竞速写了「至少 1 个 bot」，理由是「单人开不了计时」。实测不成立：计时器不看准备状态，孤身在准备阶段跑，分段与总时间照常走，只是这局永远不进正式赛、没有名次结算。所以限制拿掉，0–15 任意。

| 位置 | 旧 | 新 |
| --- | --- | --- |
| `onModeChange()` | 竞速 `bots < 1` 时强写 `1` | 只解禁步进器，不动数值 |
| `buildArgs()` | `race ? Math.max(1, bots) : bots` | `bots`（决斗仍锁 1） |
| `modeHint()` | `起点门 · 单人不计时` | `0 bot 只计时不开赛` |

实测（`qq_probe.hta` 直接 `ddPick(11)` + 取 `buildArgs(getOpts())`）：

```
bots0 hasAddbot=false maxclients=4
cmd0=+set bot_enable 1 … +set sv_maxclients 4 +set g_doWarmup 1 +set sv_warmupReadyPercentage 1
     +set g_warmup 10 … +map arkinholm race +wait 120 +team F +wait 180 +team F
bots2 hasAddbot=true maxclients=4 tail=+map arkinholm race +addbot keel 3 F +addbot wrack 3 F …
TDM(5 bot) → 竞速：bots 保持 5，disabled=false
```

`tools/test-args.js` 补了三条竞速 0 bot 断言（不带 `+addbot`、槽位夹到 4、仍带 `+map`），并把旧注释「竞速也带 bot（≥1 才开计时）」改掉。文档同批修订：README 特性表与「0 个 bot 也照跑」、`docs/01` 两处、`docs/03` 补「计时器不看准备状态」、`docs/04` 的竞速 hint 行。

## 1.3.4 — 2026-12-23

**文案再核一遍（6 处）+ 右栏对齐基线**

1.3.3 定的口径里有一条没说清：「同类字段要同构，一个事实只说一次」。这一版按这条扫出的具体问题：

| 旧 | 新 | 为什么 |
| --- | --- | --- |
| `文件名 FILE NAME` | `快捷方式名 SHORTCUT NAME` | 只产出一个 `.lnk`；`FILE NAME` 没说是哪个文件，`NAME` 没说是谁的名字 |
| `Steam 路径 PATH` | `Steam 路径 STEAM PATH` | 和 `游戏路径 GAME PATH` 同构；单独一个 `PATH` 不说明是什么路径 |
| `游戏安装 INSTALL` + `游戏目录 GAME DIR` | `游戏路径 GAME PATH` | 同一件事挂两层标签；区块标题已经是字段名，值那行只留裸路径 |
| `PK3 2 · 地图 149 · 预览图 174` | `PK3 2 · 地图 149` | 预览图数就在右边 `预览图 174/174` 按钮上，同一个数写两处 |
| toast `未读到游戏目录` | `未读到游戏路径` | 和界面标签同一个词 |
| 每个双语标签都加 ` · ` | 中文 + 空格；中点只留给并列值 | 40 多个标签各挂一个点是装饰噪声 |

`FILTER MAPS` 维持原样并写明理由：搜索框占位符是提示语，祈使短语与中文「筛选地图」同序；`MAPS FILTER` 是名词组合，会读成控件名。`LNK NAME` 也没采纳：`LNK` 是扩展名，全站标签不带扩展名。

**右栏对齐**（实测坐标，窗口 820×548，内容区 316…807）：

- `#advRow` 去掉左侧 ≡ 图标（11px + 9px 边距）与 2px 内边距 —— 旧版「高级设置」比「游戏模式」右缩 22px
- `#outRow` 去掉 2px 内边距，「快捷方式」与上面标签同列
- `.step` 补 4px 上边距 —— 旧版数字步进器比难度 chip 高 4px（`383` vs `387`），现在两者都是 `383…412`
- `#advRow .car` 与 `#outPath` 的右边缘从 805 收到 807，跟 `#teamHint` / `#skillTxt` 齐平

验证：`getBoundingClientRect` 探针写入 `%TEMP%
ects2.txt`，左边缘全部 316、右边缘全部 807；像素扫描 x=330/580/700 三列，控件上下边界都在 `383/412`。`tools/test-dom.js`（id 71 / 引用 44 / onclick 24 / 函数 138）、`tools/test-args.js` 全 PASS。

删掉 `#infoShots`：它只被 `updateInfo()` 写、没人读第二遍，计数在 `updateThumbBtn()` 里已经算过。

## 1.3.3 — 2026-12-23

**界面文案按官方口径重写，附一张对照表**

同一个东西在两个地方叫两个名：地图行尾写 `FFA`，下拉框写 `DEATHMATCH · 死斗`；「Steam 路径」的英文小标又是 `STEAM`；「快捷方式名称」标 `NAME`；筛选第一项写「模式」，看不出它说的是「当前模式能跑的地图」。这一版按「每个字到底在说什么」重定，并把结论落成 `docs/04-文案对照.md`（位置 / 实际意义 / 中文 / 英文），以后改文案先改表再改 HTA。

五条口径（同时抄进 `docs/04` 与 `<style>` 顶部注释）：

1. 一个东西只有一个名字。模式只有「中文 + 官方缩写」两副面孔，官方全名只进 tooltip 和文档
2. 中文在前，英文在后，分隔符 ` · `
3. 名词双语，句子单语：字段名 / 按钮 / 标签 / 空态标题双语；机制提示、报错、toast 只有中文
4. 值、计数、路径不加英文（`149 / 149`、`PK3 2 · 地图 149 · 预览图 174`）
5. 英文小标 8px / 1px 字距 / 大写 / 不斜体；模式缩写同档但亮一档（`#5f7d95`）

改动清单（节选，全表在 `docs/04` 第 6 节）：

| 旧 | 新 | 为什么 |
| --- | --- | --- |
| 下拉 `DEATHMATCH · 死斗`，行尾 `FFA` | 下拉 `死斗 FFA`，行尾 `FFA` | 一个模式两个名字，看着像两个模式 |
| `Steam 路径 STEAM` | `Steam 路径 PATH` | 品牌名被当成了字段英文名 |
| `快捷方式名称 NAME` | `文件名 FILE NAME` | 有歧义；它决定磁盘上的文件名 |
| chip `模式 MODE` | `本模式` | 原意是「当前模式能跑的地图」，重点在「本模式」 |
| `缩略图` / `预览图` 混用 | 全站 `预览图` | 同一批 levelshot |
| `本地资源 LOCAL FILES` | `游戏安装 INSTALL` | 那块是游戏目录 / 包数 / 图数 / 抽图开关，是安装事实 |
| `命令预览 COMMAND` | `命令行 COMMAND LINE` | 展示的是完整命令行 |
| `输出 OUTPUT` | `快捷方式 SHORTCUT` | 不是游戏输出，是将要生成的 .lnk |
| 行尾键名硬拼（`ONEFLAG`/`AD`） | `MODES[].ab`（`1F`/`A&D`） | 官方缩写与 `toUpperCase()` 结果不一样 |
| `R / B 分队` | `自动补人少的一队` | 说的是程序行为（按人数补边），不是让玩家按 R/B |
| 空态 `no match / 无匹配` | `无匹配 · NO MATCH` | 原来英文在前、斜杠分隔，与全站规则相反 |
| 占位 `地图预览图槽位` | `无预览图 · NO PREVIEW` | 「槽位」是设计用语 |

实现上几处值得记的：

- `mapTag()` 不再对 arena 键名做 `toUpperCase()`，改为查 `MODES[].ab`；没有 arena 标签的图**留空**而不是写 `ANY`/`N/A` —— 一列一百多个 `N/A` 只是噪声，留空本身就在说「这图没写 arena 标签」
- 下拉框的值与项都是 `中文 缩写`（`死斗 FFA`），官方全名进 `title`；`DUEL`/`RACE` 的缩写与全名相同，项里不再重复写一遍
- 三个筛选 chip 只有中文：292px 的筛选行要同时放 chip、计数和两个视图按钮，双语 chip 实测要 216px，溢出；英文进 `title`（算账见 `docs/04` 第 4 节）
- `.ddBox i` 改成 `.ddBox > i`：值里的缩写也是 `<i>`，原来的选择器会把缩写绝对定位到右边缘、正好盖住下拉箭头
- 删掉死代码 `tagHtml()`：没人调用，而且拼的是裸键名
- 两处中文名修正：CA「团队竞技」→「竞技场」（与 TDM 撞名）、FT「冰冻标记」→「冰冻」（Freeze Tag 的 tag 是抓人游戏，不是标记）
- 空态统一成「标题（双语）+ 副句（中文）」两段式，`.mrow.nodata .mtag` 放回 9.5px 并解除大写
- 高级行摘要：`默认 · DEFAULT` / `已改 n 项 · CHANGED`

验证：

```bash
node tools/test-dom.js
# 元素 id 72 个，JS 引用 45 个，onclick 处理函数 24 个，函数定义 138 个 → ALL PASS
node tools/test-args.js
# 12 模式 × insta 开关 → ALL PASS
grep -o 'font-size: *[0-9.]*px' quick-quake.hta | sort -u
# 8 / 9.5 / 10.5 / 11.5 / 13 / 15（六级没被新增文案破坏）
```

实机 820×548 逐屏截图核对：主界面、下拉展开（12 项）、网格视图、高级设置、改过文件名后的 `已改 1 项 · CHANGED`。

## 1.3.2 — 2026-12-23

**字体收成六级，斜体一个不留**

界面里的字号一度有 14 种（7 / 8 / 8.5 / 9 / 9.5 / 10 / 10.5 / 11 / 11.5 / 12 / 12.5 / 13 / 14 / 15），字距十几种，同一个「英文小标」在不同地方分别是 7px、8px、8.5px；更要命的是 `<i>` 的斜体只在部分选择器里被 `font-style: normal` 罩住，于是 `NAME` 是正体、`LOCAL FILES` 是斜体，同一屏里两套写法。

现在只有六级，`<style>` 顶部写了这份表，新增文字必须挂到其中一级：

| 级别 | 字号 | 用在哪 |
| --- | --- | --- |
| display | 15 | 当前地图名 |
| title | 13 | 品牌、两个主按钮、步进 `−` `+`、`★` `×` `›` 字形 |
| body | 11.5 | 输入框、下拉、列表与瓦片里的地图名、行标题、面板标题、页脚按钮 |
| label | 10.5 | 字段标签、段标题、chip、开关、小按钮、缩略图占位 |
| meta | 9.5 | 计数、路径、提示、状态、toast、行尾说明、版本号 |
| en | 8 | 英文小标：大写、1px 字距、永不斜体 |

- **英文小标只由一条规则产生**：`.plab .en / .lb i / .sec b i / #advRow b i / #outRow label i / .fch i / #adv .ahd b i` 共用一套 8px / 400 / 1px，再加 `i, em { font-style: normal }` 兜底。`本地资源 LOCAL FILES` 原来是斜体，就是漏在兜底之外
- 按钮里的英文副标 `.en2` 改成 `color: inherit; opacity: .5`，跟着按钮自己取色：橙底上压成深褐、青底上压成浅青，不再一律用灰蓝
- chips 里的 `☆` 之前跟英文小标同一档（7px），小到看不清，单独给 `.fch i.star` 10.5px
- 命令预览 10 → 10.5、行高 1.65 → 1.6，仍是等宽；等宽只用于数据（地图名、路径、计数、命令行），标签与说明一律用 UI 字体
- 字距也归到每级一档：en 1px、meta/label .5px、body 与数值 0

验证方式很土但有效——统计不同取值：

```bash
grep -o 'font-size: *[0-9.]*px' quick-quake.hta | sort -u
# 8 / 9.5 / 10.5 / 11.5 / 13 / 15
grep -c 'font-style: italic' quick-quake.hta
# 0（只有 font-style: normal）
```

界面文字全部收口之后，`i` 元素不再是「随手写个斜体」的入口，只表示「跟着父级走的强调」，具体样式由级别决定。

## 1.3.1 — 2026-12-23

**启动不再闪边框、没有最大化了、预设值和手填值分开显示**

1.3.0 上线后收了七条反馈，都是观感和「一眼看不出哪些是自己改的」这类问题。参数拼装、扫描链路一行未动。

| # | 问题 | 处理 |
| --- | --- | --- |
| 1 | 启动闪一下白标题栏 | 首帧前把窗口挪到屏幕外，边框拆完再显形（见下） |
| 2 | 最大化没意义 | 按钮、`winMax()`、`WS_MAXIMIZEBOX` 相关常量全删 |
| 3 | 窗口按钮歪、高级设置有错位 | `−`/`×` 改 CSS 画，命中区 40×40；高级设置按 14px 网格重排 |
| 4 | 双语要更简、更准 | 标签中英并置，按钮内嵌英文副标，能用一个符号就不写句子 |
| 5 | 下边栏留白窄、元素不对齐 | 统一 14px，列表与按钮底边对齐在 y=532 |
| 6 | 列表下「就绪 · N 张图 / M 张预览」多余 | 整块删掉，结果类消息改成标题栏右侧 3 秒 toast |
| 7 | 预设值/提示跟手填值一个色 | `.auto` 类 + 三档亮度，见下 |

**启动不再闪现原生标题栏。** 以前是先把窗口摆出来、再让助手异步摘 `WS_CAPTION`，那零点几秒里系统标题栏是真实存在的。现在 `<head>` 里赶在首次绘制之前执行 `window.resizeTo(1,1); window.moveTo(-32000,-32000)`，助手加 `-Done` 参数，`frame` 成功后写 `%TEMP%\quick-quake\qqwin.done`；`bootFrame()` 每 50ms 轮询这个文件（上限 2s = 40 次），见到才 `moveTo` / `resizeTo` 显形，超时就带原生边框照露。

逐帧抓窗口矩形验证：

| 时刻 | 矩形 | 说明 |
| --- | --- | --- |
| 60 / 140 / 220 / 320 / 450 ms | `(-32000,-32000)`，136×39 | 1×1 客户区 + 原生边框，全程在屏幕外 |
| 650 ms | `(550,242,1370,790)`，`client == win` | 边框已摘、尺寸居中，此刻才可见 |

代价是启动多约 0.6s 空白，换来屏幕上从头到尾没出现过带标题栏的窗口。

**预设值、提示、手填三种文字分三档亮度。** 判据不是「有内容」，而是「内容是否等于自动算出来的那个值」：`markAuto(el, !nameDirty)` 给输入框挂 `auto` 类，`#adv input[type=text].auto` 用 `#4b6580`。实机取像素：

| 种类 | 颜色 | 例子 |
| --- | --- | --- |
| 字段标签 | `(109,135,160)` | `快捷方式名称` / `NAME` |
| 预设与提示 | `(75,101,128)` | 自动生成的 `QL FFA aerowalk`、默认 Steam 路径、`+set g_…` 占位 |
| 用户手填 | `(207,224,238)` | 自己敲的名字、改过的路径 |

这里踩了两个坑，都是「看着像没生效」：

- **灰字一度怎么都改不掉。** 把 `.auto` 临时改成人眼不可能认错的纯红，重启后确实变红——说明类和选择器都没问题，是 `#6f8ba3` 在这个字号下和正文分不开。测像素才定案，改到 `#4b6580`。
- **只按 Esc 也算「已改 1 项」。** 名称框挂的是 `onkeyup="onName()"`，光标在框里按 Esc 关面板会触发 keyup，直接把 `nameDirty` 置真，灰字变白、高级设置那行还显示 `已改 1 项`。改成拿值和 `defaultName()` / `steamAuto` 比：只有真不一样才算改过。

顺带清掉 IE 原生输入框右侧那个白色清除叉（`input::-ms-clear{display:none}`），并把高级设置里 `浏览` 按钮拉到与输入框同高 28px。

**杂项**

- 标题栏右侧消息：过程类（`扫实体表…`、`可用图 N 张`）不出声，结果类（`已生成 QL FFA aerowalk.lnk`）绿字 3 秒后自清
- chip 文案 `模式 MODE` / `全部 ALL` / `收藏 ☆`，标题栏右侧只留 `ESC`
- `tools/test-dom.js` 修正：`<head>` 里新加的藏窗口脚本同样是 `<script language="JScript">`，原来按第一个脚本标签切界面，导致 id 统计成 0、全部误判 PASS

## 1.3.0 — 2026-12-23

**主界面按结构稿重排：820×548、自绘标题栏，杂项全收进二级面板**

1.2.7 是 1224×861 的三栏，参数、路径、统计全摊在首屏。这一版按结构稿重做：窗口 820×548，左边只管找图，右边只管配这一局，其余塞进一个覆盖层。

| 区域 | 尺寸 | 内容 |
| --- | --- | --- |
| 标题栏 | 40px | 品牌 + `v1.3.0` + 拖拽区，右侧 `− □ ×` |
| 左栏 | 316px | 搜索、筛选 chip、计数、列表/网格切换、地图列表 |
| 右栏 | 504px | 预览、名称、模式、Bot、难度、高级设置、输出、两个按钮 |

**没有系统标题栏了。** `hta:application caption="no" border="none"` 在带 `X-UA-Compatible: IE=edge` 时被 mshta 无视——8 组对照 HTA 用 `GetWindowRect` / `GetClientRect` 比客户区偏移，结论是去掉 `X-UA` 能无边框，但 `documentMode` 掉到 5（带 doctype）或 7（不带），flex 布局与 `background-size` 全废。所以保留 `IE=edge` 拿文档模式 11，启动时由隐藏的 `powershell.exe` 助手摘掉 `WS_CAPTION|WS_THICKFRAME|WS_SYSMENU|WS_MINIMIZEBOX|WS_MAXIMIZEBOX|WS_BORDER` 再定尺寸居中（机制写在 `docs/03`）。代价是开机有 0.3–0.6 秒的原生标题栏闪现。

**左栏**

- 搜索框 30px，放大镜是 CSS 画的，不引外部资源；空格分词即时筛
- 三态 chip：`当前模式` / `全部` / `收藏`，取代原来的 `ALL` 复选框——三个状态互斥，checkbox 表达不了
- 计数 `149 / 149` 灰字贴右，视图切换（列表/网格）在最右
- 列表行 40px：46×28 缩略图（TGA/DDS 落深色占位块）、名称、母模式标签、收藏星。选中行 `#1d2c3a` 底 + 橙色左条 + 缩略图橙边
- 网格视图 2 列瓦片，缩略图 16:9，名称与星标在下方
- 收藏写 `.hta` 同目录的 `quick-quake.fav.txt`（取不到时退回 `%TEMP%\quick-quake\fav.txt`），重启仍在

**右栏**

- 16:9 预览 `flex:1` 吸收多余高度，`background-size:cover` 裁切，没图时是占位块
- 名称行：地图名 + 母模式 + 26×26 收藏按钮，与列表里的星标双向同步
- 模式行右端是这一局的分队提示（`R / B 分队`、`无阵营 · 混战`）；12 个模式的下拉改双列 6 行，单列 336px 会顶出窗口
- Bot 数量（`−`/输入/`+`）与难度（5 格 + 右端 `3 · Hurt Me Plenty`）两行排满
- `高级设置` 行右端显示 `默认` 或 `已改 n 项`，不打开也知道动没动过参数
- 输出行只显示相对路径 `.\QL FFA aerowalk.lnk`
- 46px 主次按钮：橙色 `生成快捷方式`、青边 `立即启动`

**高级设置覆盖层**（700×500，62% 遮罩）

快捷方式名称 + 输出路径、附加参数、Steam 路径 + 浏览、命令预览 + 复制、本地资源扫描（`缩略图 174/174`、`重新扫描`、游戏目录与 `PK3 2 · 地图 149 · 预览图 174`）、页脚 `恢复默认` / `完成`。ESC 与点遮罩都能关。1.2.8 那批自绘滚动条（抽屉、预览框、命令框）并入本版，原生白条一处不剩。

**实测**（`GetWindowRect` / `GetClientRect` + `PrintWindow` 截图 + 真实鼠标事件注入）

| 项 | 结果 |
| --- | --- |
| 窗口 | `win=client=820×548`，居中于 (550,242)，客户区与窗口矩形重合 |
| 拖标题栏 | (400,20)→(200,60)，窗口精确平移 (−200,+40) |
| 最大化 | 820×1032（屏高），列表多出若干行、预览吸收多余高度，控件不被拉宽；还原回 (550,242) |
| 最小化 | `ShowWindow(6)`，窗口置 (−32000,−32000)，点任务栏还原 |
| Esc / 点遮罩 / `完成` | 三条路径都能关覆盖层 |
| 生成 | `QL FFA aerowalk.lnk`，arguments 与 1.2.7 逐字一致（含 `+set g_doWarmup 1 +set sv_warmupReadyPercentage 1`） |

参数拼装、扫描、缓存、实体过滤这条链一行没动。

## 1.2.7 — 2026-12-23

**下拉框和滚动条换成自绘的深色版本**

两处 Windows 原生控件在深色界面里格外扎眼，而且都改不了：

| 控件 | 问题 |
| --- | --- |
| 模式 `select` | 展开的列表是系统弹层，白底，CSS 够不着 |
| 地图列表滚动条 | 文档模式 11 里 `scrollbar-*-color` 已失效，只能是系统白条 |

改法：

1. 模式下拉改成 `div` 自绘（`ddBox` 显示值、`ddList` 展开、隐藏 `input` 存值），配色沿用面板：`#080c11` 底、`#22303f` 边、选中项橙色左边框 + `#ffb070` 字、箭头用 CSS 三角，展开时变橙。
2. 地图列表改 `overflow:hidden`，自己画滑块（10px 宽，`#1c2a38`，悬停变亮）。滚轮、拖滑块、点空白翻页三条路径都接上，`mlUpdate()` 在 `renderList` 末尾重算滑块高度和位置。

实测（真实鼠标事件注入，非 DOM 断言）：滚轮 6 格滚到 `divineintermission`、拖滑块到 `coldwar` 段、点空白翻一页，滑块位置都跟得上；点下拉框展开、点 `CAPTURE THE FLAG` 选中，列表同步变成 46/149。

## 1.2.6 — 2026-12-23

**INSTAGIB 从 OPPONENTS 移到 MODE**

`g_instagib` 改的是这一局的规则（伤害、出生武器、地图武器全清），和对手是谁没有关系，挂在“对手”面板下面属于分类错了。现在它是 MODE 卡片里的一个变体开关，紧贴模式下拉框。

组队模式下它同样生效：bot 分到两边、各拿 rail，一枪互穿。参数侧没有任何改动。

## 1.2.5 — 2026-12-23

**修掉「选好模式和地图，双击却回到主菜单」——模式过滤改看 BSP 实体**

一次全模式实测暴露了真问题：

| 模式 | 生成的参数 | 实测 |
| --- | --- | --- |
| TDM | `+map arcanecitadel tdm` | 进图，玩家在 Blue Team |
| CTF | `+map arkinholm ctf` | 退回主菜单 |
| One Flag | `+map arkinholm oneflag` | 退回主菜单 |
| Harvester | `+map asylum har` | 退回主菜单 |

两个原因叠在一起：

1. 换模式时不清空已选地图。`FFA/aerowalk` 切到 CTF，`SEL.map` 还是 `aerowalk`，`+map aerowalk ctf` 直接退主菜单。
2. 过滤依据是 arena 标签，而标签既不全也不准：149 张图里只有 19 张有 arena 文件；反过来 arena 标着 `race` 的 `blastradius`、`wintersedge` 里一个 `race_point` 都没有。没有标签的图被当成「全都支持」。

改法：

1. 换模式后原图不满足新模式的判据就丢掉重挑（`onModeChange` 里查 `modeOk`）。
2. 过滤改读 BSP 实体段，标记 `r`=race_point、`c`=team_CTF_redflag、`d`=team_dom_point、`o`=obelisk、`m`=info_player_deathmatch。切到靠实体判定的模式（race / ctf / oneflag / dom / har / ad）时后台扫一遍，写 `%TEMP%\quick-quake\ent.cache.txt`（`#ent2`），按 pak 签名复用。
3. `ALL` 开关不再绕过实体判定的模式。

各模式本机可用图（149 张总数）：

| 模式 | 判据 | 可用 |
| --- | --- | --- |
| ffa / duel / tdm / ca / ft / rr | 死斗出生点 | 148 |
| race | race_point | 62 |
| ctf / oneflag / ad | 旗子 | 46 |
| dom | 控制点 | 55 |
| har | 方尖碑 | 47 |

实体段的判定依据（逐张图实测）：

| 试验 | 结果 |
| --- | --- |
| `arkinholm` 实体表 | 只有 dm + race_point，无旗子 → ctf 必退 |
| `asylum` 实体表 | 只有 dm，无方尖碑 → har 必退 |
| `basesiege` 实体表 | r c d m → ctf / oneflag / dom / ad / har 全部可跑 |
| `+map basesiege har` | 进图，两个方尖碑的收集计数在 HUD 上 |
| `+map basesiege ad` | 进图，Flag 目标 + 回合计时在走 |

全模式实测（工具生成 `.lnk` 后双击）：

| 模式 | 结果 |
| --- | --- |
| FFA / Duel | 落地 |
| TDM | arcanecitadel，Blue Team |
| CA | aerowalk，Blue Team，装备齐全 |
| CTF | basesiege，Blue Team，旗帜 + Middle |
| One Flag | basesiege，Flag 目标 |
| Freeze Tag | basesiege，两队，抓人提示 |
| Domination | basesiege，CAPTURE A / Base |
| Harvester | basesiege，方尖碑计数 |
| Attack & Defend | basesiege，Flag + 回合计时 |
| Red Rover | basesiege，红蓝出生台 |
| Race | arkinholm，START 门 |

耗时：冷扫实体表 6.7 秒（149 张图），之后走缓存毫秒级。

（1.2.4 是这次中间态的版本号，没有单独发布。）

## 1.2.3 — 2026-12-23

**竞速可以带 bot 了：竞速要 ≥2 人才开计时**

1.2.2 里 race 强制 bots=0，理由是「陪跑没意义」。实测这个前提是错的：竞速的准备判定和别的模式同一套，bot 会被算进已准备人数，所以「玩家 + 1 bot」按 F3 就能开跑。

实测（`campgrounds` / `arkinholm`，都是带 `race_point` 的图）：

| 参数 | 结果 |
| --- | --- |
| `+map campgrounds race` + 2 bot + 落地尾巴 | 进图站在 START，提示 `The match will begin when more players are ready` |
| 同上，按 F3 | `Race Starts in: 5` → 计时板开始走（`7:41` 起倒数），bot 在图里 |
| HTA 生成 `QL RACE arkinholm.lnk`（3 bot）+ 落地尾巴 | 进图站在 START，`RACE · 3 BOTS · SKILL 3`，F3 后同样进入倒计时 |

改动：

1. race 不再强制 bots=0，BOTS 输入框恢复可用，下限 1（`Math.max(1, bots)`），避免配出「单人竞速永远不开跑」的死配置。
2. `buildArgs` / 预览摘要共用同一套人数换算：duel 恒 1，race 至少 1，其余按界面值。
3. 竞速的模式提示补一句「≥2 人才开计时」。

## 1.2.2 — 2026-12-23

**修复：RACE 模式选普通竞技图，进图直接退回主菜单**

竞速地图不是标签，是几何：能不能跑取决于 BSP 实体段里有没有 `race_point`（起点门、计时触发点都在那儿）。`+map blastradius race` 对没有该实体的图不报错，载入后静默回主菜单，`logfile 1` 也只留启动那几行，看不出原因。

逐步查证：

| 试验 | 结果 |
| --- | --- |
| `+map blastradius race` / `+set g_gametype 2 +map blastradius` / `+map wintersedge race` | 全部退回 QL 主菜单 |
| 解 `pak00.pk3` 的 `scripts/factories.txt` | `race` 是合法 factory（`id: race`），参数没错 |
| 逐图统计 BSP 里的 `race_point` | 149 张图：87 张 0 个、43 张 2 个、其余 3–20 个；`blastradius`/`wintersedge` 都是 0 |
| `+map campgrounds race` | 能载入 Race - Campgrounds，但停在 `JOIN MATCH` |
| 上面再加 `+wait 120 +team F +wait 180 +team F` | 真正 spawn 在 START 门，`LAST TIME 0:00.000`、无限弹药 |

于是：

1. `buildArgs` 不再对 race 特判，所有模式统一挂 `+wait/+team` 落地尾巴（race 填 `F`）。
2. 新增竞速图后台扫描：切到 RACE 时隐藏起 `powershell`，逐包读 BSP 头 → 实体段 → 找 `race_point`，结果写 `%TEMP%\quick-quake\race.cache.txt`（`#race1` + `RACE <map>` 行 + `#done`），按 pak 路径/字节数/修改时间校验复用。
3. `modeOk()` 对 race 只认这份名单，`renderList` 与自动选图都走它；扫完之前列表显示「扫竞速图」，不误报「没有可用地图」。
4. 主扫描不参与：实体段 offset 中位数 4.2MB、最大 21MB（全包前缀约 784MB），塞进首屏扫描就是又一次五分钟。

实测（本机 Windows）：

| 场景 | 结果 |
| --- | --- |
| 首次切 RACE | 1.7s → 6.7s 扫完（约 5s），62/149 张可用，自动选中 arkinholm |
| 再次启动切 RACE | 走缓存，1.35s → 1.86s 就绪 |
| 生成 `.lnk` 后双击 | arkinholm race，spawn 在 START 门 |
| DEATHMATCH 对照 | 149/149 张，布局与缩略图正常 |

已知未做：竞速要至少 2 名玩家才开计时（实机提示 `The match will begin when more players join.`），而工具在 race 下强制 bots=0，单刷只有计时板不会正式开跑。

## 1.2.1 — 2026-12-23

**修复：双击快捷方式后停在 `JOIN MATCH`，人没进图**

1.2.0 的 `.lnk` 把地图、bot、模式都拉起来了，但玩家自己没落地，卡在这一屏：

```
Free For All - Aerowalk        4/4 Players
[ JOIN MATCH ]  [ SPECTATE ]
Starting Weapons  ▮ ▮ ▮
```

原因是命令缓冲跑完时客户端还没连上服务器，`team` 命令发出去是空转。硬要和 CD 抢时序没意义，于是把落地动作往后挪：在所有 `+addbot` 之后追加

```
+wait 120 +team <X> +wait 180 +team <X>
```

- `wait` 按帧算，等客户端连上再发 `team`；两段不同等待取或，冷启动慢的机器也落得上
- 非组队模式 `X = F`；组队模式（TDM / CA / CTF / One Flag / FT / Dom / Harvester / AD / RR）`X` 取 bot 人少的那一队——bot 还是 R/B 交替分，玩家补空位
- `race` 不挂这条尾巴（本来就没有 bot 和阵营）
- 副作用只有一条：落地是"自动 join"，不是点 `JOIN MATCH`，所以不会弹出选枪界面，直接拿默认装备

**验证（本机连真游戏，逐条截图确认）**

| 场景 | 结果 |
| --- | --- |
| FFA aerowalk，4 bot | 落地，`Press F3 to ready yourself` |
| CA campgrounds，3 bot（R×2 / B×1） | 落在 Blue Team，队内 2 人 |
| Duel aerowalk，1 bot | 落地，计分板显示 `Team Free` |
| 不带 `+wait`，只有 `+team F` | 停在 JOIN MATCH（复现原 bug，确认就是时序） |
| 走 HTA `GENERATE` 生成 `.lnk` 再双击 | 同上，端到端一次过 |

**已知未修**

- `race` 模式带普通竞技图（如 `blastradius`）会在载入后退回主菜单，与本次改动无关，早前版本同样如此；race 需要专门的竞速图，尚未细查。

**工具链**

- `tools/test-args.js` 补断言：尾巴必须两段、模式队形正确、位置在所有 `+addbot` 之后、`race` 不许出现
- `tools/test-dom.js` 入库（静态自检：HTML id 与 JS 引用、onclick 处理函数、两处版本号、`-applaunch`、无 `steam://`）

## 1.2.0 — 2026-12-23

「界面不卡、主界面只留该看的」这一版。核心的一步是把扫描整件事搬出 UI 线程：以前 HTA 自己解 zip，`pak00.pk3` 917MB，首屏 6s、内存 100MB–1G 抖动、190MB/s 连读五分钟；现在 HTA 从不碰 pk3，只读另一个进程写好的结果。

**性能 / 响应**

- 扫描改由隐藏的 `powershell.exe` + `System.IO.Compression.ZipFile.OpenRead` 干：只读中央目录、按需解 arena，边跑边写 `scan.prog`（`i|n|cnt|maps|shots`），收尾写 `scan.done`
- HTA 侧 `scanPoll()` 每 280ms 读一次进度文件，只画进度条和贴列表
- 新增进度条：55ms 一次平滑逼近真实进度，件数用 `cnt/(cnt+250)` 填格子，完成后 600ms 淡出。扫描再快也有东西在动，不至于让人以为程序卡死
- 首屏先画界面再干活（`setTimeout(startScan, 30)`），列表在扫描完成前显示「scanning… / 扫描中」而不是「无匹配」
- 本机实测：读缓存到列表就绪 103ms，进程起到列表就绪 616ms；冷扫描 PowerShell 侧 0.8s

**修复：缩略图要重开程序才全显示**

根因是抽图直接写最终文件名，HTA 看到 `xxx.jpg` 存在就贴上去，而那时字节还没写完 → IE 贴到坏图，同时 `THUMBS` 里已经记了这个图，不再重试。现在：

- PowerShell 先写 `xxx.jpg.part`，写完 `Move-Item -Force` 原子改名
- 列表每次重绘都重贴一遍背景（`paintCached` / `paintStep` 12ms 一片），`startThumbs()` 里清空「判死」表
- 冷扫描结束后自动在后台补一轮图，不必手按 `THUMBS`

**修复：缓存永远不命中**

`cacheSignature()` 拿 `new Date(f.DateLastModified).getTime()`（epoch 毫秒）去比 PowerShell 写的 `LastWriteTimeUtc.Ticks`（1601 起的 100ns 计数），两个口径，永远不等 → 每次启动都重扫。改成两边都用 epoch 秒，取不到时间时退化成只比字节数。

**修复：`getOpts()` 抛异常导致整屏停摆**

1.2.0 重排界面时漏掉了 `<input type="hidden" id="skill">`，`$("skill").value` 抛异常，`init()` 在 `updatePreview()` 处中断：没有状态栏、没有扫描、地图 0/0，界面看着像「什么都没发生」。补回隐藏字段，并加 `window.onerror` 把异常打到状态栏，同类问题以后看得见。

**界面**

- 主界面只留 MODE / OPPONENTS / MAPS 与 `GENERATE` + `LAUNCH`；Steam 路径、快捷方式名、EXTRA 参数、命令预览、扫描统计、THUMBS/RESCAN、ALL 全部收进右栏 `ADVANCED` 折叠抽屉
- 右栏新增选中地图大图：`levelshots` 一出就贴，底下跟着 `FFA · 5 BOTS · SKILL 4 · INSTAGIB` 一行摘要，不再是一片空面板
- 原生 `<input type="checkbox">` 换成自绘方块开关（INSTAGIB、ALL），和 chip、输入框、按钮统一到同一套边框/配色/26px 高度
- 修正 `html` 背景与三栏 `min-height: 0`，窗口底部不再露出一条白边

**工具链**

- `hta:application version` 与 `var VERSION` 均为 `1.2.0`，界面角标 `v1.2.0 · APPID 282440`
- `docs/images/ui.png` 换成 1.2.0 截图
- `docs/02-排障.md`：删掉「保存位置填了别的盘」（输出已固定本目录），重写「PK3 有数但 MAPS/SHOTS 为 0」「点了 THUMBS 没反应」「缩略图灰块」「第一次打开卡住」四节，全部对齐新的进程模型与 `.part` 原子落盘

**验证**

- `node --check` 通过；`node tools/test-args.js` → `ALL PASS（12 模式 × insta 开关 + 边界）`
- 本机实测（`baseq3` 两包，`pak00.pk3` 962052238 字节）：冷扫描 0.8s 得 149 图 / 174 预览 / 19 条 arena 标签；暖启动 616ms 出全表
- 冷启动全程截图：1.5s 时列表齐全且状态栏「后台补图…」，5.5s 时 155 张缩略图全部贴上，无需重开
- `GENERATE` 生成 `.lnk` 回读：`-applaunch 282440`、`sv_maxclients 5`、4 条 `+addbot … 3 F`、Instagib 10 条齐全，图标指向 `quakelive_steam.exe`

## 1.1.9 — 2026-12-23

**新增**

- 界面右上角显示自身版本：`v1.1.9 · APPID 282440`。之前那里只有 APPID，手上开着哪个构建全靠记；`hta:application` 的 `version` 也从 `"1.1"` 起就没动过。
- `tools/bump.sh <major.minor.patch>`：版本号只写在 `quick-quake.hta` 两处（`hta:application version` 与 `var VERSION`），界面从 `var VERSION` 读，不再有两份互不相干的手写值。
- `tools/test-args.js`：参数回归脚本。从 HTA 里直接抽 `MODES` / `BOT_NAMES` / `buildArgs` 跑，12 种模式 × insta 开关共 24 组，外加槽位夹取、队伍交替、难度透传、内置 cvar 不重复。以前这些是临时粘在 node 里的一次性脚本，这次落盘。

**文档**

- `docs/images/ui.png` 换成 1240×900 的当前界面截图（7 bot、缩略图已铺满、「已生成 QL FFA aerowalk.lnk」）。
- README 补「发版」小节与 `tools/` 目录。

**验证**

- 7 bot 回归：`.lnk` 读回 `-applaunch 282440`、`sv_maxclients 8`、7 条 `+addbot`。
- `node tools/test-args.js` → `ALL PASS（12 模式 × insta 开关 + 边界）`。
- JS 语法 `node --check` 通过；`bump.sh` 在副本上改到 9.9.9 正常，参数不合法时报用法并退 1。
- 1.1.9 界面实测：右上角显示 `v1.1.9 · APPID 282440`，149 张地图、174 张预览正常贴出。

## 1.1.8 — 2026-12-23

**新增**

- `+set sv_maxclients <bot数+1>`（夹在 4–16）。`sv_maxclients` 是存档值，本机是 8，而 bot 同样占槽位：选 7 个 bot 时玩家 + 7 = 8 刚好，再多一个就会有一个 bot 被挡在门外、静默少人。现在槽位跟着 bot 数走。
- `+set g_warmup 10`。`g_warmup` 也是存档值，本机被写成了 `"10 -novid"`（`atoi` 取到 10，暂时无害），但真被改成 99999 就会拖着热身倒计时。`sv_warmupReadyPercentage 1` 下开赛只看 ready，这条只是把倒计时钉回默认，不改变行为。

> 这两条是按引擎语义加的，**没有在游戏里实测**（凌晨不便开游戏）。风险面都很小：一个只加槽位，一个把本来就等于 10 的值写实。

**文档**

- `docs/01-参数参考.md` 补上两条参数，并记下本机 `qzconfig.cfg` 里实际能看到的 archived cvar（`g_warmup` / `g_doWarmup` / `sv_warmupReadyPercentage` / `com_introPlayed` / `sv_maxclients`），以及 Steam 版配置路径 `Quake Live\<steamid>\baseq3\qzconfig.cfg`。
- README 补实测数字：冷启动 6.1s / 热启动约 2s / THUMBS 12s 出 174 张。

## 1.1.7 — 2026-12-23

**修复**

- **点 THUMBS 提示「抽不到预览图（包里只有 TGA/DDS？）」，th 目录一个 jpg 都没有**。真凶是 HTA 写 ps1 时，JScript 字符串把正则里的反斜杠吃掉了：`\.` 变成 `.`、`\-` 变成 `-`，PowerShell 收到的字符类是 `[a-z0-9_-.]`，`_` 到 `.` 是倒序区间，正则直接编译失败（`[x-y] range in reverse order`），每一条都被外层 catch 吞掉，于是跑完写 `_done.txt`、产出 0 张。现在正则改用 `([^/]+)[.]`，一个反斜杠都不需要。
- **每次启动都全量重扫 917MB 的 pak00.pk3（启动卡几秒）**。`stepPak` 用 `f.DateLastModified.getTime()` 取时间戳，而 JScript 的 VarDate 没有 `getTime()`，抛异常 → `known=false` → 缓存永远不写，`index.txt` 只有一个 5 字节的头。改成 `new Date(f.DateLastModified).getTime()` 拿毫秒数。
- **索引文件编码**：`String(vardate)` 带中文「中国标准时间」，而 `CreateTextFile(..., false)` 按 ASCII 写，中文全变成替换字符，下次比对必然不等 → 又要重扫。索引升到 `#v3`，改读写 UTF-16，时间戳也换成纯数字。旧索引不兼容，升级后第一次启动会重扫一遍。

**清理**

- 删掉早已没人调的 base64 缩略图三件套（`thumbPath` / `loadThumb` / `saveThumb`），`th` 目录里那批 `.b64` 不再有任何代码碰它。

**变更**

- levelshots 现在覆盖 `levelshots/preview/<map>.jpg`（本机 176 条），按 `根目录 jpg/png > preview jpg/png > 根目录 tga/dds > preview tga/dds` 取一份；之前 preview 下的图既进不了缩略图，还把「预览 N 张」的计数虚高到 326。

## 1.1.6 — 2026-12-23

**修复**

- **点 THUMBS 后进程自己退出**（实测写到 33 张就没了）。原因是 HTA 里用 `document.createElement("canvas")` 逐个解 TGA，IE 内核回收不掉，几十个 canvas 之后内存见底。抽图整体改为 PowerShell + .NET `ZipArchive`，原生代码、随机访问、内存只占单个条目。
- **启动卡几秒才出列表**：之前列表只在扫描结束时渲染一次。现在先把上次的扫描缓存铺上（零 pk3 打开），再后台校验；首次扫描期间每 500ms 刷新一次列表。

**变更**

- 预览图不再走 base64 / data URL，直接从 `%TEMP%\quick-quake\th\<map>.jpg` 用 `file://` 显示。
- TGA / DDS 的 levelshots 不再解码，留占位块。
- PowerShell 不可用时自动退回内置解码，且只解视口内那几行。

## 1.1.5 — 2026-12-23

**修复**

- **点完 RESCAN 后窗口未响应、进程自己退出**。1.1.4 一帧解 250ms 的图、帧间只歇 15ms，JScript 里一张 40KB 的 jpg 就可能占住主线程几百毫秒，消息循环被饿死。改成一次只解一张、解完歇 45ms。
- 扫描时间片 200ms → 120ms，片间让出 25ms。

**变更**

- **默认不再解图**：启动只解析地图名与模式标签（纯文本），列表秒出。
- 表头新增 `THUMBS` 按钮：按一下开始补图，显示 `STOP n/总数`，再按一下停；解过的写盘缓存，下次直接显示。
- 视口内的地图优先解，同一 pk3 的名字连着处理，整个补图只开一次包。

## 1.1.4 — 2026-12-23

**修复**

- 点 `RESCAN` 会拉出一个 IE 窗口：`href="javascript:..."` 在 HTA 里会被当成页面导航。改成纯 `onclick` 的 span。
- **缩略图只解到视口那一屏**（表现为「只到 c 开头的地图就停了」）。1.1.3 只处理可见行，不滚不补。现在视口内的先出，其余按包分组后台补齐，解完的落盘缓存。

**新增**

- 解不出的图（DDS / 无 levelshots 条目）记入「无图」集合，不再每轮重试占住队列。
- 补图过程在状态栏显示 `预览 n / 总数`，结束后恢复「就绪」。

## 1.1.3 — 2026-12-23

**修复**

- **PK3 有数、MAPS 和 SHOTS 都是 0**。1.1.2 把「解析中央目录」和「解压 arena」放进同一个 `try`，任意一条 arena 抛异常就 `return null` 丢掉整个包，包里的地图和缩略图一并不见了。现在地图名与 levelshot 坐标在解 arena 之前就落进结果，arena 逐条 `try/catch`，单条失败只跳过那一条。
- 单条目加 8MB 上限，坏包声明的天文数字 `usize` 不再变成 `new Array(2^31)`。
- 取不到文件大小/修改时间的包不再被静默跳过，而是无条件重扫；一个条目都没读出的包不写进缓存。

**新增**

- SCAN 卡右上角 `RESCAN`：删掉索引并强制重建。
- 索引文件加 `#v2` 头，旧格式直接丢弃，避免被上一次的空记录钉死。
- 扫到包但一张图都没有时，把 `base / bq / pk3 / unread / noCD / err / sample` 写进 `%TEMP%\quick-quake\diag.txt`。

## 1.1.2 — 2026-12-23

**修复**

- **首次扫描把磁盘和内存榨干**（实测 100MB–1G 内存抖动、190MB/s 连续读五分钟）。根因是缩放图阶段「一张没解完就关包、下一帧重开」，一个几百 MB 的 pk3 被反复整包读入。改为一个包只开一次流、跨帧复用。
- 扫描阶段不再为 `arena` 二次开包：读中央目录时顺手解完本包的 arena 再关。

**新增**

- 扫描结果落盘缓存 `%TEMP%\quick-quake\index.txt`，按包的「大小 + 修改时间」校验，命中后零磁盘 IO。
- 缩略图落盘缓存 `%TEMP%\quick-quake\th\*.b64`（data URL 纯 ASCII，文本写入不会损坏）。
- 读不出的包计数显示在状态栏，不再静默吞掉。

## 1.1.1 — 2026-12-23

**修复**

- **地图列表为空**。1.1.0 用 `Shell.Application.NameSpace(pk3)` 读 pk3，在部分系统上对 zip 直接返回空目录，异常又被 try/catch 吞掉，表现是 SCAN 卡里 GAME 正确而 MAPS 为 0。改为自解析 zip：读 EOCD → 中央目录 → 按需 inflate 单个条目，全程只用 `ADODB.Stream` 取字节，不再依赖 explorer 的 zip 外壳。

**新增**

- 内置 raw DEFLATE 解码（stored / 固定 Huffman / 动态 Huffman），不需要外部解压工具。
- SCAN 卡新增 `PK3` 计数。
- 缩略图只解码视口附近的行，滚动时补解；解出的图以 data URL 直接挂到 CSS，不写临时文件。

**移除**

- `CopyHere` 解包、`%TEMP%\quick-quake` 缩略图缓存、解包熔断计数（整条异步通道作废）。

## 1.1.0 — 2026-12-23

界面重做 + 地图模块换成真实枚举。

**改名**

- 工具文件 `QL快捷方式生成器.hta` → `quick-quake.hta`，窗口标题、applicationname 同步

**界面**

- 三栏布局：左栏参数、中栏地图、右栏命令与两个主按钮
- 视觉换成深黑底 + Intel 赛事那种冷蓝主色，橙色只留给出主按钮和活动高亮；等宽字体用于地图名与命令行
- 全部文案改成英文短标题 + 中文补充（`MODE 模式` / `GENERATE 生成快捷方式`），删掉「前提与限制」整块长文，压成左下角一行

**新增能力**

- `LAUNCH` 立即启动：不落盘，直接 `Run` 同一条 `-applaunch` 命令
- 地图列表改为扫本机 `baseq3/*.pk3` 枚举 `maps/*.bsp`，游戏里有多少张就列多少张
- 解析 `scripts/*.arena` 得到每张图实际支持的模式
- 从 `levelshots/` 抽取缩略图并缓存到 `%TEMP%\quick-quake`：JPG/PNG 直出，TGA 现场解码（未压缩/RLE，24/32bpp）转 PNG，DDS 与其它变体保留占位块
- 地图搜索框即时过滤，空格分隔多词；输入未命中的名字时列表末尾给出「USE AS MAP」直用项
- `ALL` 开关：默认全量，关掉后按当前模式过滤
- 左下 SCAN 卡片显示识别到的游戏目录、地图数、预览图数

**移除**

- 保存位置输入框、浏览按钮、三个快捷目录按钮——快捷方式固定生成在工具同目录
- 独立的地图下拉框与手动输入框，由可筛选列表取代

**工程**

- pk3 扫描与解包全部时间切片（每帧 140–300ms）执行，避免界面假死
- 解包通道连续 3 次超时即熔断，后续直接跳过，防止没有 zip 支持的环境卡死
- 缩略图队列上限 400，按列表顺序即由上到下处理

## 1.0.0 — 2026-12-23

首个可用版本，功能已在实机验证。

**核心能力**

- 单文件 `.hta` 生成器，双击即开，无安装、无外部依赖
- 12 个游戏模式全覆盖，按模式切换地图池，可手动覆盖地图名
- bot 数量（决斗锁 1 / 竞速锁 0）、难度 1–5、Instagib、快捷方式名称、保存目录、Steam 路径、附加启动参数
- 实时命令预览，一键生成 `.lnk`，生成后读回复核 `Arguments`

**关键实现决策**

- 走 `steam.exe -applaunch 282440`，不走 `steam://` 协议：后者每次启动都会弹「用自定义参数启动游戏」，且没有开关能关
- 默认生成在工具自身目录；桌面只作兜底
- 只保留一条启动通道，不做 `.url` 备选、不做启动自检面板
- 准备阶段固定为 `g_doWarmup 1` + `sv_warmupReadyPercentage 1`：bot 保持默认自动 ready，开赛与否由玩家自己按 F3 决定
- Instagib 按官方内置 factory `iffa` 全套 10 条 cvar，避免“手里是机枪、蹭一下就死”
- 针对 archived cvar 增加非 Instagib 分支的自愈四条，防止跨次启动的配置污染
- 附加启动参数插在 `+map` 之前，保证 `+set` 对本次载入的地图生效

**修过的坑**

- `.lnk` 的 `Arguments` 漏掉 `-applaunch` 前缀，表现为只把 Steam 主窗口拉到前台
- 预览与写文件两套拼装逻辑导致“预览对、实际错”，改为单一 `lnkArgs()` 并加读回复核
- 只设 `g_instagib 1` 时出生武器仍是常规套装
- 拉长 `g_warmup` 被误当作“无限打”，实际停在等开赛状态且打不出结果
- 保存目录默认落在桌面、Steam 路径无默认值、`BrowseForFolder` 用老式对话框打不开目录树
