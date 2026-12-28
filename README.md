# Quick-Quake

**简体中文** · [English](README.en.md)

Quake Live 的 Windows 本地启动器。选好地图、模式和 Bot，直接开局，或者把一整套对局设置存成双击就能用的 Windows 快捷方式。

**[下载 QuickQuake.exe](https://github.com/samuelhou/quick-quake/releases/latest/download/QuickQuake.exe)** · [ZIP 便携包与 SHA-256 校验值](https://github.com/samuelhou/quick-quake/releases/latest) · [更新记录](CHANGELOG.md)

![Quick-Quake 中文主界面，在 aerowalk 上准备一局 3 Bot 死斗](docs/images/ui.png)

## 第一局

1. 把 `QuickQuake.exe` 放到可写目录，双击运行。需要 Windows 和 .NET Framework 4.8。无需安装启动器或以管理员身份运行。
2. 登录 Steam，确认已安装 Quake Live，且游戏已完全退出。首次扫描会从本机游戏包读取地图和预览图。左下角显示进度。
3. 例如，搜索 `campgrounds`，选择「决斗」和「LG DUEL」，把难度设为 3。决斗固定一个 Bot。
4. 点「立即启动」，进图后按默认的 **F3** 准备。想下次直接再练，点「生成快捷方式」，就会在程序旁得到 `QL LG DUEL campgrounds.lnk`。

从旧版升级时，先关闭旧版，把 EXE 放到原目录即可沿用收藏和 Bot 顺序。首次运行跟随 Windows 界面语言，右上角可随时切换 **English / 中文**。

## 地图和练习模式

| [网格选图](docs/images/grid.png) | [高级设置](docs/images/advanced.png) |
| --- | --- |
| ![campgrounds 上的 LG 练习](docs/images/grid.png) | ![Bot 顺序、挑战模式、思考时间和命令预览](docs/images/advanced.png) |

- **地图**支持列表、网格和星标收藏。「本模式」和「收藏」按玩法过滤。「全部」也显示不兼容的地图，选中时会禁用启动和生成。搜索支持空格分词，也可输入未收录的地图名并选中「手动」条目。
- **规则**有 12 种模式，可搭配 DEFAULT、LG DUEL 或 INSTAGIB。可设 0–15 个 Bot 和 5 档难度。竞速设为 0 个 Bot 即可单人练习。
- **高级设置**可以调整 33 个 Bot 的加入顺序、挑战模式和思考时间，预览并复制完整命令，添加参数或修改快捷方式名称。清空名称可恢复自动命名。「恢复默认」也会重置 Bot 顺序。

| 操作 | 快捷键 |
| --- | --- |
| 搜索地图 | Ctrl + F |
| 从搜索框选择第一项 | Enter 或 ↓ |
| 打开高级设置 | Ctrl + , |
| 移动选中的 Bot | Alt + 方向键，也可拖放 |
| 关闭面板或清空搜索 | Esc |

## 本地数据

收藏和 Bot 顺序保存在 EXE 旁的 `quick-quake.fav.txt` 和 `quick-quake.bots.txt`。语言偏好与地图缓存放在 `%LOCALAPPDATA%\QuickQuake`。其余对局设置仅在当前会话保留，可用快捷方式保存一套配置。

启动器只读游戏文件，地图和预览图取自本机。游戏本身可能会保存部分控制台变量。如果只看到内置清单，打开「高级设置」，选中正确的 `steam.exe` 并「重新扫描」。

[玩法参数与排障](docs/guide.md) · [引擎与地图判定](docs/engine.md) · [构建与测试](DEVELOPMENT.md) · [参与贡献](CONTRIBUTING.md)

源码使用 C# 和 WPF。运行 `build.cmd` 即可生成 `src\bin\QuickQuake.exe`，运行 `build.cmd test` 执行回归测试。

[MIT 许可证](LICENSE) · [第三方声明](THIRD-PARTY-NOTICES.md) · 本项目为非官方工具，与 id Software 和 Valve 无隶属关系。
