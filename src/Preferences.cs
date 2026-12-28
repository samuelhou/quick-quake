using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace QuickQuake
{
    // The original HTA stores one value per line as UTF-16 LE with a BOM.
    internal sealed class Preferences
    {
        readonly string favoritesPath, botsPath;
        public readonly string DirectoryPath;
        public readonly HashSet<string> Favorites;
        public readonly List<string> Bots;
        public string ReadError { get; private set; }

        public Preferences(string directory)
        {
            DirectoryPath = directory;
            favoritesPath = Path.Combine(directory, "quick-quake.fav.txt");
            botsPath = Path.Combine(directory, "quick-quake.bots.txt");
            Favorites = new HashSet<string>(Read(favoritesPath), StringComparer.OrdinalIgnoreCase);
            Bots = Read(botsPath).Where(MatchOptions.DefaultBots.Contains)
                                 .Concat(MatchOptions.DefaultBots).Distinct().ToList();
        }

        string[] Read(string path)
        {
            try
            {
                if (File.Exists(path))
                    return File.ReadAllLines(path).Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
            }
            catch (IOException ex) { ReadError = ex.Message; }
            catch (UnauthorizedAccessException ex) { ReadError = ex.Message; }
            return new string[0];
        }

        public void SaveFavorites() { Write(favoritesPath, Favorites.OrderBy(x => x)); }
        public void SaveBots() { Write(botsPath, Bots); }

        void Write(string path, IEnumerable<string> lines)
        {
            if (ReadError != null) throw new IOException(Lang.Text("ReadOnlyPrefs"));
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllLines(temp, lines, Encoding.Unicode);
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
