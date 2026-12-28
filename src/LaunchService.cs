using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace QuickQuake
{
    public static class LaunchService
    {
        private const string Steam = "steam.exe";

        public static string GuessSteam()
        {
            var x86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            var x64 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var fallback = Path.Combine(String.IsNullOrEmpty(x86) ? x64 : x86, "Steam", Steam);
            var alternate = Path.Combine(x64, "Steam", Steam);
            if (File.Exists(fallback)) return fallback;
            if (File.Exists(alternate)) return alternate;
            return RegistrySteam(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath")
                ?? RegistrySteam(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath")
                ?? RegistrySteam(@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam", "InstallPath")
                ?? fallback;
        }

        private static string RegistrySteam(string key, string value)
        {
            try
            {
                var folder = Registry.GetValue(key, value, null) as string;
                if (!String.IsNullOrWhiteSpace(folder))
                {
                    var candidate = Path.Combine(folder.Replace('/', '\\'), Steam);
                    if (File.Exists(candidate)) return candidate;
                }
            }
            catch (SecurityException) { }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
            catch (ArgumentException) { }
            return null;
        }

        public static string FileName(string name)
        {
            var clean = Regex.Replace(name ?? "", @"[\x00-\x1f\\/:*?""<>|]", "_").Trim();
            if (clean.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                clean = clean.Substring(0, clean.Length - 4);
            clean = clean.TrimEnd(' ', '.');
            if (clean.Length == 0) clean = "QL Quick Launch";
            if (Regex.IsMatch(clean, @"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³]) *(?:\.|$)",
                              RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                clean = "_" + clean;
            return clean + ".lnk";
        }

        // Both actions use exactly the same executable, working directory and arguments.
        // No shell, script interpreter or command-line environment expansion is involved.
        private static ProcessStartInfo Prepare(string steamExe, MatchOptions options)
        {
            if (String.IsNullOrWhiteSpace(options.Map))
                throw new InvalidOperationException(Lang.Text("SelectMap"));
            if (Regex.IsMatch(options.Map, @"[\s\x00-\x1f+;""\\/]"))
                throw new InvalidOperationException(Lang.Text("InvalidMap"));
            var exe = (steamExe ?? "").Trim().Trim('"');
            if (!File.Exists(exe) || !String.Equals(Path.GetFileName(exe), Steam, StringComparison.OrdinalIgnoreCase))
                throw new FileNotFoundException(Lang.Text("SteamMissing"), exe);
            exe = Path.GetFullPath(exe);
            var arguments = options.Arguments;
            if (arguments.IndexOfAny(new[] { '\0', '\r', '\n' }) >= 0)
                throw new ArgumentException(Lang.Text("SingleLine"));
            if (exe.Length + 3 + arguments.Length >= 32767)
                throw new ArgumentException(Lang.Text("TooLong"));
            return new ProcessStartInfo(exe, arguments) {
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(exe)
            };
        }

        public static void Play(string steamExe, MatchOptions options)
        {
            var start = Prepare(steamExe, options);
            try
            {
                using (var process = Process.Start(start))
                    if (process == null) throw new InvalidOperationException(Lang.Text("SteamNotStarted"));
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                throw new InvalidOperationException(Lang.Text("SteamFailed") + ex.Message, ex);
            }
        }

        public static void CreateShortcut(string outputPath, string steamExe, string gameDir, MatchOptions options)
        {
            var start = Prepare(steamExe, options);
            if (!String.Equals(Path.GetExtension(outputPath), ".lnk", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException(Lang.Text("ShortcutFile"));
            var destination = Path.GetFullPath(outputPath);
            var directory = Path.GetDirectoryName(destination);
            var icon = Path.Combine(directory, "quick-quake.ico");
            if (!File.Exists(icon)) icon = typeof(LaunchService).Assembly.Location;
            if (!File.Exists(icon) && !String.IsNullOrEmpty(gameDir))
                icon = Path.Combine(gameDir, "quakelive_steam.exe");
            if (!File.Exists(icon)) icon = start.FileName;

            // Save alongside the destination so a failed write or truncated readback
            // never replaces an existing preset. Only the new temporary file is removed.
            var temp = Path.Combine(directory, "qq-" + Guid.NewGuid().ToString("N") + ".lnk");
            try
            {
                var description = "Quake Live · " + options.Mode.Ab + " · " + options.Map;
                Shortcut.Write(temp, start, description, icon);
                Shortcut.Check(temp, start);
                if (File.Exists(destination)) File.Replace(temp, destination, null);
                else File.Move(temp, destination);
            }
            catch (COMException ex)
            {
                throw new IOException(Lang.Text("WriteFailed") + ex.Message, ex);
            }
            catch (PathTooLongException ex)
            {
                throw new IOException(Lang.Text("PathTooLong"), ex);
            }
            finally
            {
                try { File.Delete(temp); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    // Use the Unicode shell interface so long custom argument strings can be checked
    // without WScript.Shell's fixed-size readback buffer. Method order follows IShellLinkW.
    internal static class Shortcut
    {
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLink { }

        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int capacity, IntPtr data, int flags);
            void GetIDList(out IntPtr list);
            void SetIDList(IntPtr list);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int capacity);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string text);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int capacity);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int capacity);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
            void GetHotkey(out short value);
            void SetHotkey(short value);
            void GetShowCmd(out int value);
            void SetShowCmd(int value);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int capacity, out int index);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, int reserved);
            void Resolve(IntPtr window, int flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
        }

        internal static void Write(string path, ProcessStartInfo start, string description, string icon)
        {
            var link = (IShellLinkW)new ShellLink();
            try
            {
                link.SetPath(start.FileName);
                link.SetArguments(start.Arguments);
                link.SetWorkingDirectory(start.WorkingDirectory);
                link.SetShowCmd(1);
                link.SetDescription(description);
                link.SetIconLocation(icon, 0);
                ((IPersistFile)link).Save(path, true);
            }
            finally { Marshal.FinalReleaseComObject(link); }
        }

        internal static void Check(string path, ProcessStartInfo expected)
        {
            var link = (IShellLinkW)new ShellLink();
            try
            {
                ((IPersistFile)link).Load(path, 0);
                var value = new StringBuilder(32768);
                link.GetPath(value, value.Capacity, IntPtr.Zero, 0);
                if (!String.Equals(value.ToString(), expected.FileName, StringComparison.OrdinalIgnoreCase))
                    throw new IOException(Lang.Text("BadTarget"));
                value.Clear();
                link.GetArguments(value, value.Capacity);
                if (!String.Equals(value.ToString(), expected.Arguments, StringComparison.Ordinal))
                    throw new IOException(Lang.Text("BadArgs"));
            }
            finally { Marshal.FinalReleaseComObject(link); }
        }
    }
}
