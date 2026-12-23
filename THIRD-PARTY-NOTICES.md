# 第三方声明

quick-quake 本身只包含作者自己写的代码与一个自绘徽标。它**不打包、不分发任何游戏资源**，运行时只读本机已安装的游戏文件。

## 商标与名称

- **Quake Live**、**Quake**、**id Software** 是 id Software LLC / ZeniMax Media 的商标或注册商标
- **Steam**、**Valve** 是 Valve Corporation 的商标或注册商标
- 工具名、界面文案里出现这些名字，只为说明它能启动哪个游戏，不表示任何隶属、赞助或背书关系

本工具非官方，与 id Software、Valve 无关；相关名称归各自所有者。

## 不分发的游戏资源

以下内容**不在本仓库、也不在发布包里**，运行期全部从用户本机的安装目录读取：

| 资源 | 来源 | 用途 |
| --- | --- | --- |
| `maps/*.bsp` | 本机 `baseq3/*.pk3` | 列出可选地图 |
| `levelshots/*` | 同上 | 预览图（只在本机解出到 `%TEMP%`） |
| `scripts/factories.txt` 的语义 | 游戏引擎行为 | 决定参数为什么写两遍（`docs/03`） |

生成的 `.lnk` 里含 `-applaunch 282440`，这是 Quake Live 在 Steam 上的 AppID；AppID 与游戏本体属于 Valve 与 id Software。

## 仓库内的其他内容

| 内容 | 归属 |
| --- | --- |
| `quick-quake.hta` 全部代码、自绘徽标（base64 内嵌） | 作者 samuelhou，见 `LICENSE` |
| 运行期生成的 `quick-quake.ico` | 由同一个自绘徽标转换，随工具 |
| 界面字体（Segoe UI / Consolas / Tahoma） | Microsoft，系统自带，不内嵌、不分发 |
| 宿主 `mshta.exe`、`powershell.exe` | Microsoft Windows 组件，不随包分发 |
| `tools/*.js` | 作者自写，只用 Node 内置模块，无 npm 依赖 |

仓库里没有第三方开源库，因此没有需要随附的许可证文本。
