using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace QuickQuake
{
    public sealed class MapInfo
    {
        public string Name { get; private set; }
        public string ThumbPath { get; private set; }
        public bool HasThumb { get { return Shot != null; } }
        public string ModeText { get; private set; }
        internal readonly string Entities;
        internal readonly Levelshot Shot;

        // A name typed by the player may refer to a workshop map outside baseq3.
        public MapInfo(string name) : this(name, null, null, "") { }

        internal MapInfo(string name, string entities, Levelshot shot, string directory)
        {
            Name = name;
            Entities = entities;
            Shot = shot;
            ThumbPath = directory.Length == 0 ? "" :
                Path.Combine(directory, "map_" + name + (shot == null ? ".jpg" : shot.Extension));
            ModeText = entities == null ? "" :
                String.Join(" · ", Mode.All.Where(m => Supports(m.Id)).Select(m => m.Ab));
        }

        // Keep filtering and tooltips in lockstep. Few stock maps include an
        // .arena file, and those declarations often omit playable modes.
        public bool Supports(string modeId)
        {
            switch (modeId)
            {
                case "race":    return Has('r');
                case "ctf":     return Has('c');
                case "oneflag": return Has('n');
                case "dom":     return Has('d');
                case "har":     return Has('o');
                case "ad":      return Has('p');
                default:        return Entities == null || Has('m');
            }
        }

        private bool Has(char entity) { return Entities != null && Entities.IndexOf(entity) >= 0; }

        public bool Matches(string query)
        {
            if (String.IsNullOrWhiteSpace(query)) return true;
            return query.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)
                .All(word => Name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }

    public sealed class MapCatalog
    {
        public List<MapInfo> Maps { get; internal set; }
        public string GameDir { get; internal set; }
        internal string SourceKey, WarningKey;
        internal int ReadErrors;
        public string Source
        {
            get
            {
                string text = Lang.Text(SourceKey);
                if (IsFallback) return text + Lang.Text("Estimates");
                if (ReadErrors > 0) return text + Lang.Format("Errors", ReadErrors);
                return WarningKey == null ? text : text + Lang.Text(WarningKey);
            }
        }
        public bool IsFallback { get; internal set; }
        public bool FromCache { get; internal set; }
        public int PackageCount { get { return Packages.Length; } }
        public int ThumbCount { get { return Maps.Count(m => m.HasThumb); } }
        internal string[] Packages = new string[0];
    }

    public static partial class MapLibrary
    {
        public static MapCatalog Scan(string steamExe, bool force, Action<string, int> progress,
                                      CancellationToken token)
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return Scan(steamExe, force, progress, token, Path.Combine(local, "QuickQuake", "maps"));
        }

        public static MapCatalog Scan(string steamExe, bool force, Action<string, int> progress,
                                      CancellationToken token, string cacheRoot)
        {
            token.ThrowIfCancellationRequested();
            if (progress == null) progress = delegate { };
            var catalog = new MapCatalog { GameDir = "" };
            string directory;
            try
            {
                catalog.GameDir = LocateGame((steamExe ?? "").Trim().Trim('"'));
                if (catalog.GameDir.Length == 0) return Fallback(catalog, "NoGame");
                catalog.Packages = Directory.GetFiles(Path.Combine(catalog.GameDir, "baseq3"))
                    .Where(p => p.EndsWith(".pk3", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToArray();
                if (catalog.PackageCount == 0) return Fallback(catalog, "NoPk3");
                directory = Path.Combine(Path.GetFullPath(cacheRoot), Signature(catalog.Packages));
            }
            catch (ArgumentException) { return Fallback(catalog, "InvalidPath"); }
            catch (NotSupportedException) { return Fallback(catalog, "InvalidPath"); }
            catch (IOException) { return Fallback(catalog, "Unreadable"); }
            catch (UnauthorizedAccessException) { return Fallback(catalog, "Denied"); }

            string index = Path.Combine(directory, "maps.tsv");
            if (!force && TryLoad(catalog, index))
            {
                catalog.FromCache = true;
                catalog.SourceKey = "Cache";
                progress(catalog.Source, 100);
                return catalog;
            }

            int errors = ReadPackages(catalog, directory, progress, token);
            token.ThrowIfCancellationRequested();
            if (catalog.Maps.Count == 0) return Fallback(catalog, "NoMaps");
            catalog.SourceKey = "Scan";
            if (errors > 0) catalog.ReadErrors = errors;
            else
            {
                try { Save(catalog, index); }
                catch (IOException) { catalog.WarningKey = "CacheFailed"; }
                catch (UnauthorizedAccessException) { catalog.WarningKey = "CacheReadOnly"; }
            }
            progress(catalog.Source, 100);
            return catalog;
        }

        private static string LocateGame(string exe)
        {
            if (exe.Length == 0) return "";
            string root = Directory.Exists(exe) ? exe : Path.GetDirectoryName(exe);
            if (String.IsNullOrEmpty(root)) return "";
            root = Path.GetFullPath(root);
            string local = Path.Combine(root, "steamapps", "common", "Quake Live");
            if (Directory.Exists(Path.Combine(local, "baseq3"))) return local;
            string vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(vdf)) return "";
            // Steam has used both numbered keys and nested path fields.
            const string pattern = @"""(?:path|[0-9]+)""\s*""([^""]+)""";
            foreach (string line in File.ReadLines(vdf))
            {
                foreach (Match match in Regex.Matches(line, pattern, RegexOptions.IgnoreCase))
                {
                    string path = match.Groups[1].Value.Replace(@"\\", @"\");
                    if (!Regex.IsMatch(path, @"^(?:[a-zA-Z]:[\\/]|\\\\)")) continue;
                    string game = Path.Combine(path, "steamapps", "common", "Quake Live");
                    if (Directory.Exists(Path.Combine(game, "baseq3"))) return game;
                }
            }
            return "";
        }

        // Keep thumbnails and map metadata on the same generation of PK3 data.
        private static string Signature(string[] packages)
        {
            var text = new StringBuilder("QuickQuake/maps/1\n");
            foreach (string package in packages)
            {
                var file = new FileInfo(package);
                text.AppendFormat(CultureInfo.InvariantCulture, "{0}\t{1}\t{2}\n",
                    file.FullName.ToLowerInvariant(), file.Length, file.LastWriteTimeUtc.Ticks);
            }
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(text.ToString())), 0, 12)
                    .Replace("-", "");
        }

        private static void Save(MapCatalog catalog, string path)
        {
            WriteAtomic(path, stream =>
            {
                using (var writer = new StreamWriter(stream, Encoding.UTF8, 4096, true))
                {
                    foreach (MapInfo map in catalog.Maps)
                    {
                        var shot = map.Shot;
                        writer.WriteLine("{0}\t{1}\t{2}\t{3}", map.Name, map.Entities,
                            shot == null ? -1 : shot.Package, shot == null ? "" : shot.Entry);
                    }
                    writer.WriteLine("#done");
                }
            });
        }

        private static bool TryLoad(MapCatalog catalog, string index)
        {
            if (!File.Exists(index)) return false;
            try
            {
                var maps = new List<MapInfo>();
                string directory = Path.GetDirectoryName(index);
                foreach (string row in File.ReadLines(index))
                {
                    if (row == "#done" && maps.Count > 0)
                    {
                        catalog.Maps = maps;
                        return true;
                    }
                    string[] fields = row.Split('\t');
                    int package;
                    if (fields.Length != 4 || !ValidName.IsMatch(fields[0]) ||
                        !Regex.IsMatch(fields[1], "^[rcndopm]*$") ||
                        !Int32.TryParse(fields[2], out package) ||
                        package < -1 || package >= catalog.PackageCount) return false;
                    Levelshot shot = Levelshot.Parse(package, fields[3]);
                    if (package == -1 ? fields[3] != "" : shot == null || shot.Map != fields[0]) return false;
                    maps.Add(new MapInfo(fields[0], fields[1], shot, directory));
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return false;
        }

        private static void WriteAtomic(string path, Action<Stream> write)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string staging = path + "." + Guid.NewGuid().ToString("N") + ".part";
            try
            {
                using (var stream = new FileStream(staging, FileMode.CreateNew, FileAccess.Write)) write(stream);
                if (File.Exists(path)) File.Replace(staging, path, null);
                else File.Move(staging, path);
            }
            finally { if (File.Exists(staging)) File.Delete(staging); }
        }

        private static MapCatalog Fallback(MapCatalog catalog, string reason)
        {
            // The original 52 offline names and best-effort special-mode tags.
            const string names =
                "aerowalk:m almostlost:m arcanecitadel:md asylum:mdo battleforged:m blackcathedral:m " +
                "bloodlust:mc bloodrun:mdop brimstoneabbey:m campgrounds:mdop catalyst:m corrosion:m " +
                "courtyard:mc cure:m deadandgone:m demonkeep:mc dreadful:m elder:m furiousheights:m " +
                "hearth:m hektik:m hiddenfortress:mdop houseofdecay:m ironworks:mcnp longestyard:mcnp " +
                "lostworld:m misfired:m monastery:m namelessplace:mc overkill:mdo purgatory:mc " +
                "qzpractice1:mr qzpractice2:mr qztourney7:m reformed:m retribution:m siberia:mcn " +
                "silence:m sinister:m stonekeep:mcnp stronghold:mcn terminalheights:m terminus:m " +
                "thunderstruck:m tornado:m toxicity:m trinity:m verticalvengeance:m warehouse:m " +
                "wargrounds:m windsongkeep:m ztntourney1:m";
            catalog.IsFallback = true;
            catalog.SourceKey = reason;
            catalog.Maps = names.Split(' ').Select(item => item.Split(':'))
                .Select(pair => new MapInfo(pair[0], pair[1], null, "")).ToList();
            return catalog;
        }
    }
}
