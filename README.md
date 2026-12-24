# quick-quake

**手痒想打 Quake Live，还得慢慢翻地图、一个个加 bot？不用了。** 不翻列表，不干等——把这一局配好（模式、地图、bot），存成快捷方式，双击就是这一局。

单文件 Windows 工具（`.hta`），双击即开，不装、不联网、不改动游戏文件。

当前版本 **1.4.18** · 2026-12-24 · [English](README.en.md)

![界面](docs/images/ui.png)

## 能做什么

- **一键开打**：12 种模式、149 张本地地图，配置好这一局（含 bot 数量与难度）后存成 `.lnk`，以后双击就进这个局面
- **三种变体**：照模式原样（`DEFAULT`）、只留闪电枪 + 无限弹药 + 100% 吸血（`LG DUEL`）、轨道炮一枪死（`INSTAGIB`，bot 准度随难度 0.2→1 线性拉满）
- **bot 陪练**：0–15 个，5 档官方难度，名字取自官方名单；高级设置里拖名牌可调加入顺序，名字按顺序从前拿；挑战模式（`bot_challenge`）与思考时间（`bot_thinktime`）也可调
- **进图先等你**：bot 凑不满准备人数，开不开赛由你按 ready 决定；竞速模式 0 bot 也能单人计时

## 用起来

需要 Windows 与已安装的 Quake Live（Steam 版）。从 [Releases](https://github.com/samuelhou/quick-quake/releases) 取最新的 `quick-quake-X.Y.Z.zip`，解压出里面的 `quick-quake.hta`，放到任意目录，双击：

1. 左栏筛地图、选地图
2. 右栏定模式、变体、bot 数量与难度
3. 点 `生成快捷方式`，或 `立即启动`

Steam 路径默认 `C:\Program Files (x86)\Steam\steam.exe`，不对就去 `高级设置` 改。生成的快捷方式落在 `.hta` 同目录，想换地方就把整个文件挪走。

**用之前注意两条**：Steam 得在运行（托盘也算），游戏得先关着——两条不满足时，命令会被静默丢弃，表现只是把窗口切到前台。

## 文档

| 文档 | 内容 |
| --- | --- |
| [CHANGELOG](CHANGELOG.md) | 每个版本改了什么 |
| [docs/01-参数参考](docs/01-参数参考.md) | 每条 cvar 的作用与默认值 |
| [docs/02-排障](docs/02-排障.md) | 出问题按现象查 |
| [docs/03-引擎机制](docs/03-引擎机制.md) | 为什么这么写参数 |
| [DEVELOPMENT](DEVELOPMENT.md) | 架构、构建、发版 |
| [CONTRIBUTING](CONTRIBUTING.md) | 报问题与提改动 |

## 许可

[MIT](LICENSE)：随便用、改、再分发，保留版权与许可声明即可。

Quake Live 与 Quake 是 id Software LLC / ZeniMax Media 的商标，Steam 与 Valve 是 Valve Corporation 的商标。本工具非官方，与二者无关，也不打包任何游戏资源；第三方归属见 [THIRD-PARTY-NOTICES](THIRD-PARTY-NOTICES.md)。
