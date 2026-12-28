using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace QuickQuake
{
    internal static class Smoke
    {
        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                var app = new App();
                string root = Path.GetFullPath(args.Length == 0 ? "smoke" : args[0]);
                Directory.CreateDirectory(root);
                var scratch = Directory.CreateDirectory(Path.Combine(root, Guid.NewGuid().ToString("N")));
                File.WriteAllText(Path.Combine(scratch.FullName, "language.txt"), "zh");
                File.WriteAllLines(Path.Combine(scratch.FullName, "quick-quake.bots.txt"), new[] { "xaero", "xaero", "unrecognized" }, System.Text.Encoding.Unicode);
                var window = new MainWindow(scratch.FullName, Path.Combine(root, "mapscache"));
                window.Test(root);
                window.TestStartup();
                LaunchTest.Run(scratch.FullName);
                MapsTest.Main(new[] { Path.Combine(scratch.FullName, "fixtures") });
                Console.WriteLine("WPF smoke tests passed.");
                app.Shutdown();
                return 0;
            }
            catch (Exception ex) { Console.WriteLine(ex); return 1; }
        }
    }

    public partial class MainWindow
    {
        static void Check(bool ok, string test) { if (!ok) throw new Exception("Smoke: " + test); }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr hwnd, out WindowBounds.RectPx rect);

        void CheckBounds()
        {
            WindowState = WindowState.Maximized;
            Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate { }));
            var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            WindowBounds.MonitorInfo monitor;
            WindowBounds.RectPx actual;
            Check(WindowBounds.TryMonitor(handle, out monitor), "monitor");
            Check(GetWindowRect(handle, out actual), "window");
            var work = monitor.Work;
            Console.WriteLine("Maximized {0},{1}-{2},{3}  Work {4},{5}-{6},{7}", actual.Left, actual.Top,
                actual.Right, actual.Bottom, work.Left, work.Top, work.Right, work.Bottom);
            Check(actual.Equals(work), "maximize fits work area");
            WindowState = WindowState.Normal;
        }

        internal void TestStartup()
        {
            // Run the actual WPF load and ContentRendered path without showing an interactive window.
            Opacity = 0;
            ShowInTaskbar = false;
            ShowActivated = false;
            catalog = null;
            Show();
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            DateTime end = DateTime.UtcNow.AddSeconds(45);
            timer.Tick += delegate
            {
                if ((job == null && catalog != null) || DateTime.UtcNow > end) frame.Continue = false;
            };
            timer.Start();
            Dispatcher.PushFrame(frame);
            timer.Stop();
            Check(job == null && catalog != null, "startup scan");
            Check(Play.IsEnabled && Generate.IsEnabled, "ready on startup");
            Console.WriteLine("Startup complete: {0} maps, fallback={1}", catalog.Maps.Count, catalog.IsFallback);
            CheckBounds();
            VerifyGridScroll();
            Hide();
        }

        static T Child<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null || parent is T) return parent as T;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                T result = Child<T>(VisualTreeHelper.GetChild(parent, i));
                if (result != null) return result;
            }
            return null;
        }

        void VerifyGridScroll()
        {
            Browser.AllMaps.IsChecked = Browser.GridView.IsChecked = true;
            var list = Browser.List;
            Action flush = delegate
            {
                list.UpdateLayout();
                Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate { }));
                list.UpdateLayout();
            };
            flush();
            var panel = Child<TilePanel>(list);
            Check(panel != null && panel.ExtentHeight > panel.ViewportHeight, "tile scrollbar");
            panel.MouseWheelDown();
            flush();
            Check(panel.VerticalOffset > 0, "mouse wheel");
            int last = list.Items.Count - 1;
            foreach (int index in new[] { last, 0, last / 2, last })
            {
                list.SelectedIndex = index;
                list.ScrollIntoView(list.SelectedItem);
                flush();
                var item = list.ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem;
                Check(item != null && item.IsSelected, "scroll to item " + index);
                Check(options.Map == catalog.Maps[index].Name, "selected map " + index);
                if (catalog.Maps[index].HasThumb)
                {
                    var image = Child<Image>(item);
                    DateTime deadline = DateTime.UtcNow.AddSeconds(4);
                    while (image != null && image.Source == null && DateTime.UtcNow < deadline)
                    {
                        Thread.Sleep(10);
                        flush();
                    }
                    Check(image != null && image.Source != null, "thumbnail " + index);
                }
            }
            Browser.ListView.IsChecked = true;
            flush();
            Browser.GridView.IsChecked = true;
            flush();
            Check(list.ItemContainerGenerator.ContainerFromIndex(last) != null, "restore grid selection");
            Browser.Search.Text = "campgrounds";
            flush();
            Check(list.Items.Count == 1 && list.ItemContainerGenerator.ContainerFromIndex(0) != null, "filter after scroll");
            Browser.Search.Clear();
            flush();
            Check(list.Items.Count == catalog.Maps.Count, "clear grid search");
            Console.WriteLine("Grid scroll and thumbnail checks passed.");
        }

        void Snapshot(string file, int width, int height)
        {
            var size = new Size(width, height);
            Frame.Measure(size);
            Frame.Arrange(new Rect(size));
            Frame.UpdateLayout();
            Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate { }));
            Frame.UpdateLayout();
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(Frame);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var stream = File.Create(file)) encoder.Save(stream);
        }

        static System.Collections.Generic.IEnumerable<GlyphRun> Glyphs(Drawing drawing)
        {
            var glyph = drawing as GlyphRunDrawing;
            if (glyph != null) yield return glyph.GlyphRun;
            var group = drawing as DrawingGroup;
            if (group != null)
                foreach (var child in group.Children)
                    foreach (var run in Glyphs(child)) yield return run;
        }

        void CheckBotLabels(string root, string language)
        {
            var row = Advanced.BotAttributes;
            var labels = new[] { Advanced.ChallengeLabel, Advanced.ThinkLabel };
            var baselines = labels.SelectMany(label =>
                Glyphs(VisualTreeHelper.GetDrawing(label)).Select(g =>
                    label.TranslatePoint(g.BaselineOrigin, row).Y)).ToArray();
            Console.WriteLine("{0} label baselines: {1}", language, String.Join(", ", baselines));
            Check(baselines.Length >= 4 && baselines.Max() - baselines.Min() < 0.5, "bot label baselines");
            Func<TextBlock, string> text = label => String.Concat(label.Inlines.OfType<System.Windows.Documents.Run>().Select(r => r.Text));
            Check(text(labels[0]).Contains(Lang.Text("Challenge")) && text(labels[1]).Contains(Lang.Text("Think")), "translated labels");
            foreach (int dpi in new[] { 96, 120, 144, 192 })
            {
                double scale = dpi / 96.0;
                var bitmap = new RenderTargetBitmap((int)Math.Ceiling(row.ActualWidth * scale),
                    (int)Math.Ceiling(row.ActualHeight * scale), dpi, dpi, PixelFormats.Pbgra32);
                var visual = new DrawingVisual();
                using (var dc = visual.RenderOpen())
                {
                    var rect = new Rect(row.RenderSize);
                    dc.DrawRectangle(Sheet.Background, null, rect);
                    dc.DrawRectangle(new VisualBrush(row), null, rect);
                }
                bitmap.Render(visual);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using (var stream = File.Create(Path.Combine(root, language + "-" + dpi + ".png"))) encoder.Save(stream);
            }
        }

        internal void Test(string root)
        {
            lastSteam = Advanced.SteamPath;
            catalog = MapLibrary.Scan(lastSteam, false, null, CancellationToken.None, Path.Combine(root, "mapscache"));
            if (!catalog.IsFallback) MapLibrary.Extract(catalog, null, CancellationToken.None);
            Console.WriteLine("Catalog: {0} maps, fallback={1}", catalog.Maps.Count, catalog.IsFallback);
            Browser.LoadCatalog(catalog, options.Mode);
            Report(catalog.Source, 0);
            UpdateLibraryInfo();
            Check(options.Order.Length == 33 && options.Order.First() == "xaero", "repair bot order");
            Check(Play.IsEnabled && Browser.Current != null, "default selection");
            if (Browser.Current.HasThumb) Check(Hero.Source != null, "hero");
            Snapshot(Path.Combine(root, "main.png"), 960, 748);
            SwitchLanguageClick(null, null);
            Check(Lang.English && Lang.Read(languageFile) && options.Mode.Title == "Free for All", "English persisted");
            Snapshot(Path.Combine(root, "main-en.png"), 960, 748);
            SwitchLanguageClick(null, null);
            string name = options.Map;
            Browser.ToggleFavorite(name);
            Check(new Preferences(prefs.DirectoryPath).Favorites.Contains(name), "save favorites");
            Browser.Favorites.IsChecked = true;
            Check(Browser.List.Items.Count == 1, "favorites");
            Browser.AllMaps.IsChecked = true;
            MeasureViews();
            Modes.SelectedIndex = 1;
            Check(!BotStep.IsEnabled && options.Bots == 1, "duel");
            Modes.SelectedIndex = 0;
            Bots.Text = "99";
            Check(options.Bots == 15, "max bots");
            Bots.Text = "5";
            Insta.IsChecked = true;
            Check(options.Variant == "insta" && options.Arguments.Contains("+bot_instaGibAimSkill 0.6"), "insta");
            Snapshot(Path.Combine(root, "grid.png"), 858, 568);
            Browser.Search.Text = "my_custom_map";
            Browser.List.SelectedIndex = 0;
            Check(options.Map == "my_custom_map" && Play.IsEnabled, "manual map");
            Browser.Search.Text = "";
            Browser.List.SelectedIndex = 0;
            ShowAdvanced(null, null);
            Advanced.Extra.Text = "+set name example";
            Advanced.MoveBot(0, 1);
            Func<string> preview = () => String.Concat(Advanced.Preview.Inlines.OfType<System.Windows.Documents.Run>().Select(r => r.Text));
            Check(preview().Contains("example +addbot anarki"), "live command");
            Check(new Preferences(prefs.DirectoryPath).Bots[1] == "xaero", "save bot order");
            Advanced.Think.Text = "1200";
            Check(options.Think == 1000, "think");
            Advanced.Think.Text = "100";
            Advanced.Off.IsChecked = true;
            Check(options.Challenge == false, "challenge");
            Check(preview() == options.FullCommand(Advanced.SteamPath), "highlight preserves command");
            Snapshot(Path.Combine(root, "advanced.png"), 960, 748);
            CheckBotLabels(root, "zh");
            Console.WriteLine("Settings viewport: {0}, overflow: {1}", Advanced.Scroll.ViewportHeight, Advanced.Scroll.ScrollableHeight);
            Check(Advanced.Scroll.ScrollableHeight < 1, "settings fit default viewport");
            string command = options.FullCommand(lastSteam);
            SwitchLanguageClick(null, null);
            Check(preview() == command && options.FullCommand(lastSteam) == command, "same command after language switch");
            Snapshot(Path.Combine(root, "advanced-en.png"), 960, 748);
            CheckBotLabels(root, "en");
            Snapshot(Path.Combine(root, "advanced-tall.png"), 1100, 880);
            Check(Advanced.CommandScroll.ActualHeight > 100, "command preview expands");
            Snapshot(Path.Combine(root, "advanced-small.png"), 858, 568);
            Check(Advanced.Scroll.ScrollableHeight > 0, "small window can scroll");
            SwitchLanguageClick(null, null);
            Check(!Lang.English && !Lang.Read(languageFile), "Chinese persisted");
            HideSheet();
            SwitchLanguageClick(null, null);
            Modes.SelectedIndex = 2;
            Snapshot(Path.Combine(root, "tdm-en.png"), 858, 568);
            ShowAbout(null, null);
            Snapshot(Path.Combine(root, "about-en.png"), 960, 748);
            HideSheet();
            SwitchLanguageClick(null, null);
            Modes.SelectedIndex = 4;
            Browser.AllMaps.IsChecked = true;
            if (!catalog.IsFallback)
            {
                Browser.List.SelectedIndex = catalog.Maps.FindIndex(m => !m.Supports("ctf"));
                Check(!Play.IsEnabled && !Generate.IsEnabled, "incompatible");
            }
            catalog = MapLibrary.Scan("", false, null, CancellationToken.None, root);
            Browser.LoadCatalog(catalog, options.Mode);
            Report(catalog.Source, 0);
            Snapshot(Path.Combine(root, "offline.png"), 960, 748);
        }

        void MeasureViews()
        {
            Action layout = delegate
            {
                Frame.Measure(new Size(960, 748));
                Frame.Arrange(new Rect(0, 0, 960, 748));
                Frame.UpdateLayout();
                Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate { }));
                Frame.UpdateLayout();
            };
            layout();
            foreach (var tab in new[] { Browser.GridView, Browser.ListView, Browser.GridView, Browser.ListView, Browser.GridView })
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                tab.IsChecked = true;
                layout();
                watch.Stop();
                int live = Enumerable.Range(0, Browser.List.Items.Count).Count(i => Browser.List.ItemContainerGenerator.ContainerFromIndex(i) != null);
                Console.WriteLine("{0}: {1} ms, {2} of {3} containers", tab.Name, watch.ElapsedMilliseconds, live, Browser.List.Items.Count);
            }
        }
    }
}
