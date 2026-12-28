using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace QuickQuake
{
    public partial class MapBrowser : UserControl
    {
        Preferences prefs;
        MapCatalog catalog;
        Mode mode;
        bool refreshing;
        readonly Dictionary<string, Task<BitmapImage>> thumbnails = new Dictionary<string, Task<BitmapImage>>();
        readonly SemaphoreSlim loaders = new SemaphoreSlim(2);
        CancellationTokenSource generation = new CancellationTokenSource();
        public MapInfo Current { get; private set; }
        public bool CanPlay { get { return Current != null && (catalog.IsFallback || !catalog.Maps.Contains(Current) || Current.Supports(mode.Id)); } }
        public event Action Changed;
        public event Action<string> Error;

        public MapBrowser() { InitializeComponent(); }

        internal void Initialize(Preferences preferences) { prefs = preferences; }
        internal void ChangeLanguage() { Refresh(true); }

        public void LoadCatalog(MapCatalog data, Mode selectedMode)
        {
            catalog = data;
            generation.Cancel();
            generation.Dispose();
            generation = new CancellationTokenSource();
            thumbnails.Clear();
            Current = Current == null ? null : data.Maps.FirstOrDefault(x => x.Name == Current.Name);
            SetMode(selectedMode);
        }

        public void SetMode(Mode value)
        {
            mode = value;
            if (catalog == null) return;
            if (Current == null || !Current.Supports(value.Id))
                Current = catalog.Maps.FirstOrDefault(x => x.Supports(value.Id));
            Refresh(true);
            Changed();
        }

        public void RefreshPictures()
        {
            if (catalog == null) return;
            foreach (var item in thumbnails.Where(p => p.Value.IsCompleted && p.Value.Result == null).ToList())
                thumbnails.Remove(item.Key);
            foreach (Row row in List.Items) row.Retry();
            Changed();
        }

        public static BitmapImage Picture(MapInfo info, int width)
        {
            if (info == null || !File.Exists(info.ThumbPath)) return null;
            try
            {
                using (var stream = File.OpenRead(info.ThumbPath))
                {
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.StreamSource = stream;
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.DecodePixelWidth = width;
                    image.EndInit();
                    image.Freeze();
                    return image;
                }
            }
            catch (IOException) { }
            catch (NotSupportedException) { }
            catch (FileFormatException) { }
            catch (UnauthorizedAccessException) { }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            catch (System.Runtime.InteropServices.COMException) { }
            return null;
        }

        async Task<BitmapImage> Decode(MapInfo info, CancellationToken token)
        {
            await loaders.WaitAsync().ConfigureAwait(false);
            try
            {
                if (token.IsCancellationRequested) return null;
                return await Task.Run(() => Picture(info, 224)).ConfigureAwait(false);
            }
            finally { loaders.Release(); }
        }

        Task<BitmapImage> Thumbnail(MapInfo map)
        {
            Task<BitmapImage> task;
            if (!thumbnails.TryGetValue(map.Name, out task))
                thumbnails.Add(map.Name, task = Decode(map, generation.Token));
            return task;
        }

        sealed class Row : INotifyPropertyChanged
        {
            public event PropertyChangedEventHandler PropertyChanged;
            BitmapImage image;
            bool requested;
            int requestId;
            public MapInfo Map;
            public MapBrowser Owner;
            public string Badge { get; set; }
            public string Name { get { return Map.Name; } }
            public bool Favorite { get { return Owner.prefs.Favorites.Contains(Name); } }
            public string Tip { get { return Name + (Map.ModeText.Length == 0 ? "" : "\n" + Map.ModeText); } }
            public BitmapImage Image
            {
                get
                {
                    if (!requested && Map.HasThumb) Load();
                    return image;
                }
            }
            public void Retry()
            {
                if (!requested || image != null) return;
                requested = false;
                if (PropertyChanged != null) Load();
            }
            async void Load()
            {
                requested = true;
                int id = ++requestId;
                var task = Owner.Thumbnail(Map);
                bool cached = task.IsCompleted;
                var result = await task;
                if (id != requestId) return;
                image = result;
                var handler = PropertyChanged;
                if (!cached && handler != null) handler(this, new PropertyChangedEventArgs("Image"));
            }
            public string Monogram { get { return Name.Substring(0, Math.Min(2, Name.Length)).ToUpperInvariant(); } }
        }

        void Refresh(bool reveal)
        {
            if (catalog == null) return;
            string q = Search.Text.Trim().ToLowerInvariant();
            var rows = new List<Row>();
            foreach (var map in catalog.Maps)
            {
                if (!map.Matches(q)) continue;
                if (Favorites.IsChecked == true && !prefs.Favorites.Contains(map.Name)) continue;
                bool ok = map.Supports(mode.Id);
                if (AllMaps.IsChecked != true && !ok) continue;
                rows.Add(new Row { Map = map, Owner = this, Badge = ok ? "" : catalog.IsFallback ? "?" : Lang.Text("Incompatible") });
            }
            if (Regex.IsMatch(q, @"^[\w.-]+$") && !catalog.Maps.Any(x => x.Name == q))
                rows.Add(new Row { Map = new MapInfo(q), Owner = this, Badge = Lang.Text("Manual") });

            refreshing = true;
            List.ItemsSource = rows;
            List.SelectedItem = rows.FirstOrDefault(x => Current != null && x.Name == Current.Name);
            refreshing = false;
            if (reveal && List.SelectedItem != null) List.ScrollIntoView(List.SelectedItem);
            Empty.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            Empty.Text = Favorites.IsChecked == true ? Lang.Text("NoFavorites") : Lang.Text("NoMatches");
            Count.Text = rows.Count + " / " + catalog.Maps.Count;
        }

        void FilterChanged(object sender, RoutedEventArgs e)
        {
            if (List == null) return;
            bool empty = Search.Text.Length == 0;
            Placeholder.Visibility = SearchHint.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            Clear.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
            Refresh(false);
        }

        void ViewChanged(object sender, RoutedEventArgs e)
        {
            if (List == null) return;
            bool grid = GridView.IsChecked == true;
            List.ItemsPanel = (ItemsPanelTemplate)Resources[grid ? "Tiles" : "Rows"];
            List.ItemTemplate = (DataTemplate)Resources[grid ? "Tile" : "Row"];
            if (List.SelectedItem != null) List.ScrollIntoView(List.SelectedItem);
        }

        void Selected(object sender, SelectionChangedEventArgs e)
        {
            var row = List.SelectedItem as Row;
            if (refreshing || row == null) return;
            Current = row.Map;
            Changed();
        }

        void FavoriteClick(object sender, RoutedEventArgs e)
        {
            ToggleFavorite(((Row)((Button)sender).DataContext).Name);
        }

        public void ToggleFavorite(string name)
        {
            if (String.IsNullOrWhiteSpace(name)) return;
            if (!prefs.Favorites.Remove(name)) prefs.Favorites.Add(name);
            try { prefs.SaveFavorites(); }
            catch (Exception ex) { Error(Lang.Text("FavoriteFailed") + ex.Message); }
            if (Favorites.IsChecked == true) Refresh(false);
            else List.Items.Refresh();
            Changed();
        }

        void ClearClick(object sender, RoutedEventArgs e) { Search.Clear(); Search.Focus(); }

        void SearchKey(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) Search.Clear();
            else if ((e.Key == Key.Enter || e.Key == Key.Down) && List.Items.Count > 0)
            {
                List.SelectedIndex = 0;
                List.ScrollIntoView(List.SelectedItem);
                List.Focus();
                var first = List.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem;
                if (first != null) first.Focus();
            }
            else return;
            e.Handled = true;
        }
    }
}
