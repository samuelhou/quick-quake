using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;

namespace QuickQuake
{
    // XAML uses DynamicResource for labels. Worker threads read the same
    // immutable translations without accessing WPF's dispatcher.
    internal static class Lang
    {
        static readonly Dictionary<string, string[]> Strings = new Dictionary<string, string[]>
        {
            { "About", new[] { "关于 Quick-Quake", "About Quick-Quake" } },
            { "Minimize", new[] { "最小化", "Minimize" } },
            { "Maximize", new[] { "最大化 / 还原", "Maximize / restore" } },
            { "Close", new[] { "关闭", "Close" } },
            { "ToggleFavorite", new[] { "切换收藏", "Toggle favorite" } },
            { "Mode", new[] { "游戏模式", "Mode" } },
            { "Variant", new[] { "变体", "Variant" } },
            { "DefaultHelp", new[] { "按当前模式的默认规则对战", "Standard rules for this mode" } },
            { "LgHelp", new[] { "只用闪电枪，地图不刷物品，无限弹药，伤害 100% 回血", "Lightning gun only, no pickups, infinite ammo and 100% lifesteal" } },
            { "InstaHelp", new[] { "轨道炮与电锯，一击必杀", "Railgun and gauntlet. One hit kills." } },
            { "Bots", new[] { "Bot 数量", "Bots" } },
            { "Fewer", new[] { "减少一个 Bot", "Remove a bot" } },
            { "More", new[] { "增加一个 Bot", "Add a bot" } },
            { "Skill", new[] { "Bot 难度", "Bot skill" } },
            { "Advanced", new[] { "高级设置", "Advanced settings" } },
            { "Shortcut", new[] { "快捷方式", "Shortcut" } },
            { "Generate", new[] { "生成快捷方式", "Create shortcut" } },
            { "Launch", new[] { "立即启动", "Launch now" } },
            { "AboutText", new[] { "Quake Live 本地启动器。地图和预览图取自本机游戏包。启动器离线工作，不改动游戏文件。", "An offline Quake Live launcher. Maps and previews come from your local game files. The launcher leaves those files unchanged." } },
            { "Legal", new[] { "非官方工具，与 id Software、Valve 无关。Quake Live 及相关名称归各自所有者。", "Unofficial and unaffiliated with id Software or Valve. All trademarks belong to their respective owners." } },
            { "Search", new[] { "搜索地图或输入地图名", "Search or enter a map name" } },
            { "List", new[] { "列表", "List view" } },
            { "Grid", new[] { "网格", "Grid view" } },
            { "Compatible", new[] { "本模式", "Playable" } },
            { "All", new[] { "全部", "All" } },
            { "Favorites", new[] { "收藏", "Favorites" } },
            { "Reset", new[] { "恢复默认", "Reset defaults" } },
            { "ResetHelp", new[] { "恢复本页所有设置，包括 Bot 顺序", "Reset all settings on this page, including bot order" } },
            { "Done", new[] { "完成", "Done" } },
            { "Name", new[] { "快捷方式名", "Shortcut name" } },
            { "NameHelp", new[] { "留空可恢复自动命名", "Leave blank to restore automatic naming" } },
            { "Extra", new[] { "附加参数", "Extra commands" } },
            { "Steam", new[] { "Steam 路径", "Steam executable" } },
            { "Browse", new[] { "浏览…", "Browse…" } },
            { "Game", new[] { "游戏路径", "Game folder" } },
            { "Rescan", new[] { "重新扫描", "Rescan" } },
            { "Order", new[] { "Bot 加入顺序", "Bot join order" } },
            { "OrderReset", new[] { "默认顺序", "Reset order" } },
            { "OrderHelp", new[] { "拖动调整顺序，或选中后按 Alt + 方向键", "Drag to reorder or use Alt + arrow keys" } },
            { "Challenge", new[] { "挑战模式", "Challenge" } },
            { "Think", new[] { "思考时间", "Think time" } },
            { "Command", new[] { "命令行", "Command line" } },
            { "Copy", new[] { "复制", "Copy" } },
            { "Loading", new[] { "正在读取地图…", "Reading maps…" } },
            { "Language", new[] { "English", "中文" } },
            { "SwitchHint", new[] { "Switch to English", "切换到中文" } },
            { "SaveLanguageError", new[] { "无法保存语言偏好", "Could not save the language preference" } },
            { "Characters", new[] { "{0} 字符", "{0} characters" } },
            { "Long", new[] { " · 较长，可减少 Bot 数量或附加参数", " · Long command. Try fewer bots or extra commands." } },
            { "SelectSteam", new[] { "选择 steam.exe", "Select steam.exe" } },
            { "Copied", new[] { "命令已复制", "Command copied" } },
            { "CopyFailed", new[] { "复制失败 · ", "Copy failed · " } },
            { "OrderFailed", new[] { "排序仅本次有效 · ", "Bot order will apply to this session only · " } },
            { "FavoriteFailed", new[] { "收藏仅本次有效 · ", "Favorites will apply to this session only · " } },
            { "Incompatible", new[] { "不适用", "N/A" } },
            { "Manual", new[] { "手动", "Manual" } },
            { "NoFavorites", new[] { "暂无符合条件的收藏", "No matching favorites" } },
            { "NoMatches", new[] { "没有匹配的地图", "No matching maps" } },
            { "RaceHint", new[] { "0 Bot 只计时不开赛", "0 bots for solo timing" } },
            { "DuelHint", new[] { "1v1 · 固定 1 个 Bot", "1v1 · 1 bot" } },
            { "TeamHint", new[] { "自动补人少的一队", "Join smaller team" } },
            { "FreeHint", new[] { "无阵营 · 混战", "No teams" } },
            { "SelectMap", new[] { "先选一张地图", "Select a map first" } },
            { "InvalidMap", new[] { "地图名含有无效字符", "The map name contains invalid characters" } },
            { "SteamMissing", new[] { "找不到 steam.exe，请在高级设置中检查 Steam 路径", "Cannot find steam.exe. Check the path in Advanced settings." } },
            { "SingleLine", new[] { "启动参数须为单行", "Launch arguments must fit on one line" } },
            { "TooLong", new[] { "命令太长，请缩短附加参数", "Command too long. Shorten the extra commands." } },
            { "SteamNotStarted", new[] { "Steam 未启动", "Steam did not start" } },
            { "SteamFailed", new[] { "启动 Steam 失败，", "Could not start Steam. " } },
            { "ShortcutFile", new[] { "请选择 .lnk 快捷方式文件", "Select a .lnk shortcut file" } },
            { "WriteFailed", new[] { "Windows 无法写入快捷方式，", "Windows could not save the shortcut. " } },
            { "PathTooLong", new[] { "快捷方式路径过长，请缩短文件名或目录名", "Shortcut path too long. Shorten the file or folder name." } },
            { "BadTarget", new[] { "快捷方式目标校验失败，请检查 Steam 路径", "Shortcut target mismatch. Check the Steam path." } },
            { "BadArgs", new[] { "快捷方式参数不完整，请缩短附加参数或减少 bot 数量", "Shortcut arguments were truncated. Shorten the command or use fewer bots." } },
            { "ReadOnlyPrefs", new[] { "配置未能完整读取，已保留原文件", "Could not read all settings. The original files were preserved." } },
            { "ConfigFailed", new[] { "配置读取失败 · ", "Could not load settings · " } },
            { "NotPlayable", new[] { "当前模式不适用，请更换地图或模式", "This map does not support the selected mode" } },
            { "Unverified", new[] { "内置清单 · 模式兼容性未经本机验证", "Built-in map list · Mode compatibility is estimated" } },
            { "CustomMap", new[] { "未验证的地图", "Unverified map" } },
            { "NonePlayable", new[] { "没有适用的地图", "No compatible maps" } },
            { "Extracting", new[] { "正在提取预览图…", "Extracting previews…" } },
            { "NoPreview", new[] { "暂无预览图", "No preview available" } },
            { "Instant", new[] { "一击必杀", "One hit kills" } },
            { "Vampiric", new[] { "100% 吸血", "100% lifesteal" } },
            { "Standard", new[] { "标准规则", "Standard rules" } },
            { "AdvancedHint", new[] { "启动参数、路径与 Bot 顺序", "Commands, paths and bot order" } },
            { "Changed", new[] { "已修改 {0} 项", "Modified settings · {0}" } },
            { "Scanning", new[] { "正在扫描本地地图", "Scanning local maps" } },
            { "CheckSteam", new[] { " · 请检查高级设置中的 Steam 路径", " · Check the Steam path in Advanced settings" } },
            { "ReadFailed", new[] { "读取失败 · ", "Could not read game files · " } },
            { "ExtractFailed", new[] { "预览图提取失败 · ", "Could not extract previews · " } },
            { "NoMaps", new[] { "未读到地图", "No maps found" } },
            { "ReadingPackages", new[] { "正在读取游戏包…", "Reading game files…" } },
            { "NoGameDir", new[] { "未找到游戏目录", "Game folder not found" } },
            { "GameStats", new[] { "{0} PK3  ·  {1} 张地图", "{0} PK3  ·  {1} maps" } },
            { "Stop", new[] { "停止 ", "Stop " } },
            { "Previews", new[] { "预览图 ", "Previews " } },
            { "Replace", new[] { "替换现有快捷方式？", "Replace the existing shortcut?" } },
            { "Created", new[] { "已生成 ", "Created " } },
            { "CreateFailed", new[] { "创建失败 · ", "Could not create shortcut · " } },
            { "Sent", new[] { "已发送启动请求 · ", "Launch requested · " } },
            { "NoGame", new[] { "未找到游戏", "Game not found" } },
            { "NoPk3", new[] { "没有 PK3", "No PK3 files" } },
            { "InvalidPath", new[] { "路径无效", "Invalid path" } },
            { "Unreadable", new[] { "游戏目录无法读取", "Cannot read the game folder" } },
            { "Denied", new[] { "目录无访问权限", "Access to folder denied" } },
            { "Cache", new[] { "本地缓存", "Local cache" } },
            { "Scan", new[] { "本地扫描", "Local scan" } },
            { "Errors", new[] { " · {0} 项读取异常", " · Read errors: {0}" } },
            { "CacheFailed", new[] { " · 缓存未写入", " · Cache not saved" } },
            { "CacheReadOnly", new[] { " · 缓存只读", " · Read-only cache" } },
            { "Estimates", new[] { " · 内置清单（模式估计）", " · Built-in list (estimates)" } },
            { "ReadPackage", new[] { "正在读取 ", "Reading " } },
            { "ReadMap", new[] { "正在读取地图 ", "Reading maps " } },
            { "BspError", new[] { "BSP 文件头无效", "Invalid BSP header" } },
            { "LumpError", new[] { "实体段位置无效", "Invalid entity lump offset" } },
            { "ReadPreviews", new[] { "正在提取预览图 ", "Extracting previews " } },
            { "BadShots", new[] { "{0} 张预览图无法读取", "Unreadable previews: {0}" } },
        };

        static volatile bool english;
        public static bool English { get { return english; } }
        public static string Text(string key) { return Strings[key][english ? 1 : 0]; }
        public static string Format(string key, params object[] values)
        {
            return String.Format(CultureInfo.CurrentCulture, Text(key), values);
        }

        public static bool Read(string file)
        {
            try
            {
                if (File.Exists(file))
                {
                    string code = File.ReadAllText(file).Trim();
                    if (code == "en" || code == "zh") return code == "en";
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "zh";
        }

        public static void Apply(bool useEnglish)
        {
            english = useEnglish;
            var resources = Application.Current.Resources;
            foreach (string key in Strings.Keys) resources["L." + key] = Text(key);
        }
    }
}
