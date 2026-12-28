using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace QuickQuake
{
    public partial class MainWindow : Window
    {
        readonly MatchOptions options = new MatchOptions();
        readonly Preferences prefs;
        readonly DispatcherTimer toastTimer = new DispatcherTimer();
        readonly string cacheRoot, languageFile;
        MapCatalog catalog;
        string lastSteam, heroPath;
        CancellationTokenSource job;
        bool ready, scanning, extracting;

        public MainWindow(string directory, string cacheDirectory = null)
        {
            cacheRoot = cacheDirectory;
            string local = cacheRoot == null
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuickQuake")
                : directory;
            languageFile = Path.Combine(local, "language.txt");
            Lang.Apply(Lang.Read(languageFile));
            InitializeComponent();
            WindowBounds.Install(this);
            var area = SystemParameters.WorkArea;
            MinWidth = Math.Min(MinWidth, area.Width);
            MinHeight = Math.Min(MinHeight, area.Height);
            Width = Math.Min(Width, area.Width);
            Height = Math.Min(Height, area.Height);
            prefs = new Preferences(directory);
            toastTimer.Tick += delegate { Toast.Visibility = Visibility.Collapsed; toastTimer.Stop(); };
            Browser.Initialize(prefs);
            Browser.Changed += SelectMap;
            Browser.Error += text => Notify(text, true);
            Advanced.Changed += Refresh;
            Advanced.Notify += Notify;
            Advanced.Finished += HideSheet;
            Advanced.ScanRequested += StartScan;
            Advanced.ExtractRequested += ToggleExtraction;
            Advanced.Initialize(prefs, options);
            Modes.ItemsSource = Mode.All;
            Modes.SelectedIndex = 0;
            ready = true;
            SelectMap();
            ContentRendered += FirstScan;
            Closed += delegate { if (job != null) job.Cancel(); toastTimer.Stop(); };
        }

        void SwitchLanguageClick(object sender, RoutedEventArgs e)
        {
            toastTimer.Stop();
            Toast.Visibility = Visibility.Collapsed;
            Lang.Apply(!Lang.English);
            foreach (var mode in Mode.All) mode.RefreshTitle();
            Browser.ChangeLanguage();
            SelectMap();
            Advanced.UpdatePreview();
            UpdateLibraryInfo();
            if (job == null && catalog != null) Report(catalog.Source, 0);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(languageFile));
                File.WriteAllText(languageFile, Lang.English ? "en" : "zh");
            }
            catch (IOException) { Notify(Lang.Text("SaveLanguageError"), true); }
            catch (UnauthorizedAccessException) { Notify(Lang.Text("SaveLanguageError"), true); }
        }

        void FirstScan(object sender, EventArgs e)
        {
            ContentRendered -= FirstScan;
            if (prefs.ReadError != null) Notify(Lang.Text("ConfigFailed") + prefs.ReadError, true);
            StartScan(false);
        }

        void ModeChange(object sender, SelectionChangedEventArgs e)
        {
            if (!ready || Modes.SelectedItem == null) return;
            var mode = options.Mode = (Mode)Modes.SelectedItem;
            BotStep.IsEnabled = !mode.Duel;
            if (mode.Duel) Bots.Text = "1";
            else if (!mode.Race && options.Bots == 0) Bots.Text = "3";
            Browser.SetMode(mode);
            Refresh();
        }

        void VariantChange(object sender, RoutedEventArgs e)
        {
            if (!ready) return;
            options.Variant = (string)((RadioButton)e.OriginalSource).Tag;
            Refresh();
        }

        void SkillChange(object sender, RoutedEventArgs e)
        {
            if (!ready) return;
            options.Skill = int.Parse((string)((RadioButton)e.OriginalSource).Content);
            Refresh();
        }

        void Step(object sender, RoutedEventArgs e)
        {
            Bots.Text = Math.Max(0, Math.Min(15, options.Bots + int.Parse((string)((Button)sender).Tag))).ToString();
        }

        void DigitsOnly(object sender, TextCompositionEventArgs e) { e.Handled = !e.Text.All(char.IsDigit); }
        void CommitBots(object sender, RoutedEventArgs e) { Bots.Text = options.Bots.ToString(); }

        void BotsChange(object sender, TextChangedEventArgs e)
        {
            if (!ready) return;
            int value;
            if (!int.TryParse(Bots.Text, out value)) value = 3;
            options.Bots = options.Mode.Duel ? 1 : Math.Max(0, Math.Min(15, value));
            if (Bots.Text.Length > 0 && Bots.Text != options.Bots.ToString()) Bots.Text = options.Bots.ToString();
            Refresh();
        }

        void ToggleFavorite(object sender, RoutedEventArgs e) { Browser.ToggleFavorite(options.Map); }

        void SelectMap()
        {
            var current = Browser.Current;
            options.Map = current == null ? "" : current.Name;
            MapName.Text = current == null ? "" : current.Name;
            MapName.ToolTip = MapName.Text;
            bool favorite = prefs.Favorites.Contains(options.Map);
            Star.Content = favorite ? "★" : "☆";
            Star.Foreground = (Brush)FindResource(favorite ? "Orange" : "Ink");
            Star.Visibility = current == null ? Visibility.Collapsed : Visibility.Visible;
            MapModes.Text = current == null ? "" : !Browser.CanPlay ? Lang.Text("NotPlayable") :
                catalog.IsFallback ? Lang.Text("Unverified") :
                current.ModeText.Length == 0 ? Lang.Text("CustomMap") : current.ModeText;
            MapModes.ToolTip = MapModes.Text;
            MapModes.Foreground = Browser.CanPlay ? Brushes.AliceBlue : (Brush)FindResource("Orange");
            if (current == null || current.ThumbPath != heroPath || Hero.Source == null)
            {
                Hero.Source = MapBrowser.Picture(current, 1280);
                heroPath = current == null ? null : current.ThumbPath;
            }
            NoShot.Visibility = Hero.Source == null ? Visibility.Visible : Visibility.Collapsed;
            Placeholder.Text = current == null ? (catalog == null ? Lang.Text("Loading") : Lang.Text("NonePlayable")) :
                extracting ? Lang.Text("Extracting") : Lang.Text("NoPreview");
            Refresh();
        }

        void Refresh()
        {
            if (!ready) return;
            TeamHint.Text = options.Mode.Hint;
            TeamHint.ToolTip = options.Mode.Hint;
            VariantHint.Text = options.Variant == "insta" ? Lang.Text("Instant") : options.Variant == "lg" ? Lang.Text("Vampiric") : Lang.Text("Standard");
            SkillHint.Text = options.Variant == "insta" ? "bot_instaGibAimSkill " + options.AimSkill : MatchOptions.Skills[options.Skill];
            int count = Advanced.ChangeCount;
            Changes.Text = count == 0 ? Lang.Text("AdvancedHint") : Lang.Format("Changed", count);
            Output.Text = @".\" + Advanced.FileName;
            Output.ToolTip = Path.Combine(prefs.DirectoryPath, Advanced.FileName);
            Generate.IsEnabled = Play.IsEnabled = !scanning && Browser.CanPlay;
            if (Sheet.IsVisible || Overlay.Visibility == Visibility.Visible) Advanced.UpdatePreview();
        }

        // Cancellation guards the dispatcher too. A stale scan cannot replace newer results.
        async void StartScan(bool force)
        {
            if (job != null) job.Cancel();
            var source = job = new CancellationTokenSource();
            var token = source.Token;
            scanning = true;
            extracting = false;
            var path = lastSteam = Advanced.SteamPath;
            Report(Lang.Text("Scanning"), 1);
            UpdateLibraryInfo();
            Refresh();
            try
            {
                var report = ProgressFor(token);
                var data = await Task.Run(() => cacheRoot == null
                    ? MapLibrary.Scan(path, force, report, token)
                    : MapLibrary.Scan(path, force, report, token, cacheRoot), token);
                token.ThrowIfCancellationRequested();
                catalog = data;
                scanning = false;
                heroPath = null;
                Browser.LoadCatalog(data, options.Mode);
                if (catalog.IsFallback) Notify(catalog.Source + Lang.Text("CheckSteam"), true);
                else if (catalog.Maps.Any(m => m.HasThumb && !File.Exists(m.ThumbPath)))
                    await ExtractAsync(data, token);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { if (!token.IsCancellationRequested) Notify(Lang.Text("ReadFailed") + ex.Message, true); }
            finally { EndJob(source); }
        }

        async void ToggleExtraction()
        {
            if (extracting) { job.Cancel(); return; }
            if (scanning || catalog == null) return;
            var source = job = new CancellationTokenSource();
            try { await ExtractAsync(catalog, source.Token); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { Notify(Lang.Text("ExtractFailed") + ex.Message, true); }
            finally { EndJob(source); }
        }

        async Task ExtractAsync(MapCatalog data, CancellationToken token)
        {
            extracting = true;
            UpdateLibraryInfo();
            SelectMap();
            await Task.Run(() => MapLibrary.Extract(data, ProgressFor(token), token), token);
        }

        Action<string, int> ProgressFor(CancellationToken token)
        {
            return (text, percent) => Dispatcher.BeginInvoke(new Action(delegate
            {
                if (job == null || job.Token != token || token.IsCancellationRequested) return;
                Report(text, percent);
                if (extracting && percent % 10 == 0) UpdateLibraryInfo();
            }));
        }

        void EndJob(CancellationTokenSource source)
        {
            if (job == source)
            {
                job = null;
                scanning = extracting = false;
                if (catalog != null) Browser.RefreshPictures();
                Report(catalog == null ? Lang.Text("NoMaps") : catalog.Source, 0);
                UpdateLibraryInfo();
                Refresh();
            }
            source.Dispose();
        }

        void Report(string status, int percent)
        {
            ProgressScale.ScaleX = percent / 100.0;
            Browser.Source.Text = status + (percent > 0 && percent < 100 ? "  " + percent + "%" : "");
            Browser.Source.ToolTip = Browser.Source.Text;
        }

        void UpdateLibraryInfo()
        {
            var data = catalog;
            Advanced.Game.Text = scanning ? Lang.Text("ReadingPackages") : data == null || data.GameDir.Length == 0 ? Lang.Text("NoGameDir") : data.GameDir;
            Advanced.Game.ToolTip = Advanced.Game.Text;
            Advanced.Stats.Text = data == null || scanning ? "" : Lang.Format("GameStats", data.PackageCount, data.Maps.Count);
            int have = data == null ? 0 : data.Maps.Count(m => m.HasThumb && File.Exists(m.ThumbPath));
            int total = data == null ? 0 : data.ThumbCount;
            Advanced.Extract.IsEnabled = !scanning && (extracting || have < total);
            Advanced.Extract.Content = (extracting ? Lang.Text("Stop") : Lang.Text("Previews")) + have + "/" + total;
        }

        void GenerateClick(object sender, RoutedEventArgs e)
        {
            try
            {
                string path = Path.Combine(prefs.DirectoryPath, Advanced.FileName);
                if (File.Exists(path) && MessageBox.Show(this, Lang.Text("Replace") + "\n" + path, "Quick-Quake",
                    MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
                LaunchService.CreateShortcut(path, Advanced.SteamPath, catalog.GameDir, options);
                Notify(Lang.Text("Created") + Advanced.FileName, false);
            }
            catch (Exception ex) { Notify(Lang.Text("CreateFailed") + ex.Message, true); }
        }

        void PlayClick(object sender, RoutedEventArgs e)
        {
            try
            {
                LaunchService.Play(Advanced.SteamPath, options);
                Notify(Lang.Text("Sent") + options.Map, false);
            }
            catch (Exception ex) { Notify(ex.Message, true); }
        }

        void Notify(string message, bool error)
        {
            toastTimer.Stop();
            Message.Text = message;
            Message.ToolTip = message;
            Message.Foreground = error ? Brushes.LightSalmon : Brushes.MediumAquamarine;
            Toast.Visibility = Visibility.Visible;
            toastTimer.Interval = TimeSpan.FromSeconds(error ? 7 : 3);
            toastTimer.Start();
        }

        void ShowAdvanced(object sender, RoutedEventArgs e)
        {
            Workspace.IsHitTestVisible = false;
            KeyboardNavigation.SetTabNavigation(Workspace, KeyboardNavigationMode.None);
            Sheet.Visibility = Overlay.Visibility = Visibility.Visible;
            About.Visibility = Visibility.Collapsed;
            Advanced.UpdatePreview();
            Advanced.Scroll.ScrollToTop();
            Advanced.Done.Focus();
        }

        void ShowAbout(object sender, RoutedEventArgs e)
        {
            if (Overlay.Visibility == Visibility.Visible) HideSheet();
            Workspace.IsHitTestVisible = false;
            KeyboardNavigation.SetTabNavigation(Workspace, KeyboardNavigationMode.None);
            About.Visibility = Overlay.Visibility = Visibility.Visible;
            Sheet.Visibility = Visibility.Collapsed;
            AboutDone.Focus();
        }

        void OpenRepo(object sender, RoutedEventArgs e)
        {
            try { Process.Start("https://github.com/samuelhou/quick-quake"); }
            catch (Exception ex) { Notify(ex.Message, true); }
        }

        void CloseSheet(object sender, RoutedEventArgs e) { HideSheet(); }
        void Dismiss(object sender, MouseButtonEventArgs e) { if (e.OriginalSource == Overlay) HideSheet(); }
        void HideSheet()
        {
            Overlay.Visibility = Visibility.Collapsed;
            Workspace.IsHitTestVisible = true;
            KeyboardNavigation.SetTabNavigation(Workspace, KeyboardNavigationMode.Continue);
            More.Focus();
            if (Advanced.SteamPath != lastSteam) StartScan(false);
        }

        void WindowKey(object sender, KeyEventArgs e)
        {
            if (Overlay.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Escape) { HideSheet(); e.Handled = true; }
                return;
            }
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            if (e.Key == Key.F) { Browser.Search.Focus(); Browser.Search.SelectAll(); e.Handled = true; }
            if (e.Key == Key.OemComma) { ShowAdvanced(sender, e); e.Handled = true; }
        }

        void MinimizeClick(object sender, RoutedEventArgs e) { WindowState = WindowState.Minimized; }
        void MaximizeClick(object sender, RoutedEventArgs e) { WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; }
        void CloseClick(object sender, RoutedEventArgs e) { Close(); }
    }
}
