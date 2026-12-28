using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;

namespace QuickQuake
{
    internal static class MapsTest
    {
        private static void Check(bool result, string description)
        {
            if (!result) throw new Exception("Failed: " + description);
        }

        private static void AddMap(ZipArchive zip, string name, params string[] classes)
        {
            byte[] text = Encoding.ASCII.GetBytes(String.Join("\n",
                classes.Select(c => "{ \"classname\" \"" + c + "\" }")));
            using (var writer = new BinaryWriter(zip.CreateEntry("maps/" + name + ".bsp").Open()))
            {
                writer.Write(0x50534249);
                writer.Write(47);
                writer.Write(131072);
                writer.Write(text.Length);
                writer.Write(new byte[131072 - 16]);
                writer.Write(text);
            }
        }

        private static void Fixtures(string root)
        {
            var token = CancellationToken.None;
            string folder = Path.Combine(root, Guid.NewGuid().ToString("N"));
            string steam = Path.Combine(folder, "Steam", "steam.exe");
            string apps = Path.Combine(folder, "Steam", "steamapps");
            string library = Path.Combine(folder, "测试 Library");
            string game = Path.Combine(library, "steamapps", "common", "Quake Live");
            string packages = Path.Combine(game, "baseq3");
            Directory.CreateDirectory(apps);
            Directory.CreateDirectory(packages);
            File.WriteAllText(Path.Combine(apps, "libraryfolders.vdf"),
                "\"libraryfolders\" { \"1\" { \"path\" \"" + library.Replace(@"\", @"\\") + "\" } }");
            string pak = Path.Combine(packages, "pak00.pk3");
            using (var zip = ZipFile.Open(pak, ZipArchiveMode.Create))
            {
                AddMap(zip, "a", "race_point", "team_ctf_redflag");
                AddMap(zip, "B", "info_player_start", "TEAM_CTF_REDFLAG", "team_ctf_blueflag",
                    "team_dom_point", "team_blueobelisk", "team_ctf_redplayer", "team_ctf_blueplayer");
                AddMap(zip, "../outside", "race_point");
                using (var f = zip.CreateEntry("levelshots/preview/B.jpg").Open()) f.WriteByte(1);
                using (var f = zip.CreateEntry("levelshots/b.PNG").Open()) f.WriteByte(2);
                using (var f = zip.CreateEntry("levelshots/../outside.jpg").Open()) f.WriteByte(3);
            }
            var catalog = MapLibrary.Scan(steam, false, null, token, folder);
            Check(catalog.GameDir == game && catalog.Maps.Count == 2, "Steam library discovery");
            var a = catalog.Maps[0];
            var b = catalog.Maps[1];
            Check(a.ModeText == "RACE" && !a.Supports("ctf") && !a.Supports("ffa"), "race-only");
            Check(b.Supports("ad") && b.Supports("ctf") && b.Supports("har") && b.Supports("dom") &&
                  b.Supports("ffa") && !b.Supports("oneflag"), "entity classification");
            Check(b.HasThumb && !a.HasThumb && b.ThumbPath.EndsWith(".png"), "full image preferred");
            MapLibrary.Extract(catalog, null, token);
            Check(File.ReadAllBytes(b.ThumbPath).Single() == 2, "selected image");
            var cached = MapLibrary.Scan(steam, false, null, token, folder);
            Check(cached.FromCache && cached.Maps[1].ThumbPath == b.ThumbPath, "cache hit");
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(b.ThumbPath), "maps.tsv"), "truncated");
            Check(!MapLibrary.Scan(steam, false, null, token, folder).FromCache, "partial cache rejected");
            File.SetLastWriteTimeUtc(pak, File.GetLastWriteTimeUtc(pak).AddMinutes(3));
            Check(!MapLibrary.Scan(steam, false, null, token, folder).FromCache, "signature change");
            using (var cancel = new CancellationTokenSource())
            {
                try
                {
                    MapLibrary.Scan(steam, true, (s, p) => cancel.Cancel(), cancel.Token, folder);
                    throw new Exception("Cancellation ignored");
                }
                catch (OperationCanceledException) { }
            }
            File.WriteAllText(Path.Combine(packages, "bad.pk3"), "invalid archive");
            Check(MapLibrary.Scan(steam, false, null, token, folder).Maps.Count == 2, "bad sibling package");
            Check(!Directory.EnumerateFiles(folder, "*.part", SearchOption.AllDirectories).Any(), "atomic writes");
            Console.WriteLine("Map fixtures passed.");
        }

        public static void Main(string[] args)
        {
            var token = CancellationToken.None;
            string root = Path.GetFullPath(args.Length == 0 ? "mapscache" : args[0]);
            var fallback = MapLibrary.Scan("", false, null, token, root);
            Check(fallback.Maps.Count == 52 && fallback.IsFallback, "fallback");
            Check(fallback.Maps.Count(m => m.Supports("race")) == 2, "offline estimates");
            Check(fallback.Maps.Single(m => m.Matches("CAMP  und")).Name == "campgrounds", "multi-term");
            Check(!fallback.Maps.Any(m => m.Matches("camp aqua")), "all terms necessary");
            Fixtures(root);
            if (args.Length <= 1) return;
            var watch = Stopwatch.StartNew();
            var catalog = MapLibrary.Scan(args[1], true, null, token, root);
            Console.WriteLine("{0} packages, {1} maps, {2} shots, {3} ms, {4}",
                catalog.PackageCount, catalog.Maps.Count, catalog.ThumbCount, watch.ElapsedMilliseconds, catalog.Source);
            Check(!catalog.IsFallback && !catalog.FromCache, "scan");
            foreach (var mode in Mode.All)
                Console.WriteLine("{0}: {1}", mode.Id, catalog.Maps.Count(m => m.Supports(mode.Id)));
            if (args.Length >= 3)
            {
                var original = File.ReadLines(args[2]).Where(x => x.StartsWith("ENT\t"))
                    .Select(line => line.Split('\t')).ToDictionary(row => row[1], row => row[2]);
                Check(original.Count == catalog.Maps.Count, "map count");
                foreach (var map in catalog.Maps) Check(original[map.Name] == map.Entities, "flags " + map.Name);
                Console.WriteLine("All entity flags match HTA.");
            }
            watch.Restart();
            var cache = MapLibrary.Scan(args[1], false, null, token, root);
            Console.WriteLine("Cached scan {0} ms", watch.ElapsedMilliseconds);
            Check(cache.FromCache, "cache hit");
            Check(cache.Maps.Select(m => m.ModeText).SequenceEqual(catalog.Maps.Select(m => m.ModeText)), "modes");
            watch.Restart();
            MapLibrary.Extract(cache, null, token);
            Console.WriteLine("Extraction {0} ms", watch.ElapsedMilliseconds);
            Check(cache.Maps.Where(m => m.HasThumb).All(m => File.Exists(m.ThumbPath)), "extraction");
        }
    }
}
