using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace QuickQuake
{
    internal sealed class Levelshot
    {
        private static readonly Regex Pattern = new Regex(
            @"^levelshots/(preview/)?([a-z0-9_.-]{1,96})\.(jpg|jpeg|png)\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public int Package;
        public string Entry;
        public string Map;
        public string Extension;
        public bool IsPreview;

        public static Levelshot Parse(int package, string entry)
        {
            Match match = Pattern.Match(entry);
            if (!match.Success) return null;
            return new Levelshot {
                Package = package, Entry = entry, Map = match.Groups[2].Value.ToLowerInvariant(),
                Extension = match.Groups[3].Value.ToLowerInvariant() == "png" ? ".png" : ".jpg",
                IsPreview = match.Groups[1].Success
            };
        }
    }

    public static partial class MapLibrary
    {
        private static readonly Regex ValidName = new Regex(@"^[a-z0-9_.-]{1,96}\z");
        private static readonly Regex EntityClass = new Regex(@"""classname""\s*""([^""]+)""",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static int ReadPackages(MapCatalog catalog, string directory, Action<string, int> progress,
                                        CancellationToken token)
        {
            var maps = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var shots = new Dictionary<string, Levelshot>();
            var buffer = new byte[65536];
            int errors = 0;
            for (int i = 0; i < catalog.PackageCount; i++)
            {
                token.ThrowIfCancellationRequested();
                string package = catalog.Packages[i];
                progress(Lang.Text("ReadPackage") + Path.GetFileName(package), i * 100 / catalog.PackageCount);
                try
                {
                    using (var zip = ZipFile.OpenRead(package))
                    {
                        var levels = new List<ZipArchiveEntry>();
                        foreach (var entry in zip.Entries)
                        {
                            token.ThrowIfCancellationRequested();
                            string path = entry.FullName.ToLowerInvariant();
                            if (path.StartsWith("maps/", StringComparison.Ordinal) &&
                                path.EndsWith(".bsp", StringComparison.Ordinal)) levels.Add(entry);
                            if (!path.StartsWith("levelshots/", StringComparison.Ordinal)) continue;
                            Levelshot shot = Levelshot.Parse(i, entry.FullName), prior;
                            if (shot != null && (!shots.TryGetValue(shot.Map, out prior) ||
                                (prior.IsPreview && !shot.IsPreview))) shots[shot.Map] = shot;
                        }
                        for (int n = 0; n < levels.Count; n++)
                        {
                            token.ThrowIfCancellationRequested();
                            var level = levels[n];
                            string name = level.FullName.Substring(5, level.FullName.Length - 9).ToLowerInvariant();
                            if (!ValidName.IsMatch(name)) continue;
                            progress(Lang.Text("ReadMap") + (n + 1) + " / " + levels.Count,
                                (i * 100 + 100 * n / levels.Count) / catalog.PackageCount);
                            try { maps[name] = ReadEntities(level, buffer, token); }
                            catch (InvalidDataException) { maps[name] = null; errors++; }
                            catch (IOException) { maps[name] = null; errors++; }
                        }
                    }
                }
                catch (InvalidDataException) { errors++; }
                catch (IOException) { errors++; }
                catch (UnauthorizedAccessException) { errors++; }
            }
            catalog.Maps = new List<MapInfo>();
            foreach (var map in maps)
            {
                Levelshot shot;
                shots.TryGetValue(map.Key, out shot);
                catalog.Maps.Add(new MapInfo(map.Key, map.Value, shot, directory));
            }
            return errors;
        }

        // A BSP's first directory record points to the text entity lump.
        // Deflate streams cannot seek. Skip in bounded chunks instead of
        // allocating the entire BSP or unpacking the 900+ MB archive.
        private static string ReadEntities(ZipArchiveEntry level, byte[] buffer, CancellationToken token)
        {
            using (var reader = new BinaryReader(level.Open()))
            {
                if (reader.ReadUInt32() != 0x50534249) throw new InvalidDataException(Lang.Text("BspError"));
                reader.ReadInt32(); // BSP version
                int offset = reader.ReadInt32(), size = reader.ReadInt32();
                if (offset < 16 || offset > 256 * 1024 * 1024 || size <= 0 ||
                    size > 4 * 1024 * 1024 || (long)offset + size > level.Length)
                    throw new InvalidDataException(Lang.Text("LumpError"));
                int skip = offset - 16;
                while (skip > 0)
                {
                    token.ThrowIfCancellationRequested();
                    int count = reader.Read(buffer, 0, Math.Min(buffer.Length, skip));
                    if (count == 0) throw new EndOfStreamException();
                    skip -= count;
                }
                byte[] data = reader.ReadBytes(size);
                if (data.Length != size) throw new EndOfStreamException();
                return Classify(Encoding.ASCII.GetString(data));
            }
        }

        private static string Classify(string text)
        {
            var classes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match match in EntityClass.Matches(text)) classes.Add(match.Groups[1].Value);
            string flags = "";
            if (classes.Contains("race_point")) flags += "r";
            if (classes.Contains("team_ctf_redflag") && classes.Contains("team_ctf_blueflag")) flags += "c";
            if (classes.Contains("team_ctf_neutralflag")) flags += "n";
            if (classes.Contains("team_dom_point")) flags += "d";
            if (classes.Contains("team_redobelisk") || classes.Contains("team_blueobelisk") ||
                classes.Contains("team_neutralobelisk")) flags += "o";
            if (classes.Contains("team_ctf_redplayer") && classes.Contains("team_ctf_blueplayer")) flags += "p";
            if (classes.Contains("info_player_deathmatch") || classes.Contains("info_player_start")) flags += "m";
            return flags;
        }

        public static void Extract(MapCatalog catalog, Action<string, int> progress, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (progress == null) progress = delegate { };
            var pending = catalog.Maps.Where(m => m.HasThumb && !File.Exists(m.ThumbPath)).ToList();
            var buffer = new byte[65536];
            int done = 0, errors = 0;
            foreach (var group in pending.GroupBy(m => m.Shot.Package))
            {
                token.ThrowIfCancellationRequested();
                using (var zip = ZipFile.OpenRead(catalog.Packages[group.Key]))
                {
                    foreach (MapInfo map in group)
                    {
                        token.ThrowIfCancellationRequested();
                        var entry = zip.GetEntry(map.Shot.Entry);
                        if (entry == null || entry.Length < 1 || entry.Length > 32 * 1024 * 1024) errors++;
                        else
                        {
                            try { WriteAtomic(map.ThumbPath, output => CopyShot(entry, output, buffer, token)); }
                            catch (InvalidDataException) { errors++; }
                        }
                        done++;
                        progress(Lang.Text("ReadPreviews") + done + " / " + pending.Count, 100 * done / pending.Count);
                    }
                }
            }
            if (errors > 0) throw new InvalidDataException(Lang.Format("BadShots", errors));
        }

        private static void CopyShot(ZipArchiveEntry entry, Stream output, byte[] buffer, CancellationToken token)
        {
            using (var source = entry.Open())
            {
                int count;
                while ((count = source.Read(buffer, 0, buffer.Length)) > 0)
                {
                    token.ThrowIfCancellationRequested();
                    if (output.Position + count > entry.Length) throw new InvalidDataException();
                    output.Write(buffer, 0, count);
                }
                if (output.Position != entry.Length) throw new InvalidDataException();
            }
        }
    }
}
