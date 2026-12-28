using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Documents;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace QuickQuake
{
    public partial class AdvancedPanel : UserControl
    {
        Preferences prefs;
        MatchOptions options;
        string autoSteam, highlightedCommand;
        bool customName, updating;
        public event Action Changed, Finished, ExtractRequested;
        public event Action<bool> ScanRequested;
        public event Action<string, bool> Notify;

        public AdvancedPanel() { InitializeComponent(); }

        internal void Initialize(Preferences preferences, MatchOptions settings)
        {
            prefs = preferences;
            options = settings;
            autoSteam = LaunchService.GuessSteam();
            SetDefaults();
        }

        public string SteamPath { get { return Steam.Text.Trim().Trim('"'); } }
        public string FileName { get { return LaunchService.FileName(customName ? Shortcut.Text : options.DefaultName); } }
        public int ChangeCount
        {
            get
            {
                return new[] { customName, SteamPath != autoSteam, options.Extra.Length > 0,
                    !options.Challenge, options.Think != 100, !prefs.Bots.SequenceEqual(MatchOptions.DefaultBots) }
                    .Count(x => x);
            }
        }

        void SetDefaults()
        {
            updating = true;
            customName = false;
            Steam.Text = autoSteam;
            Extra.Clear();
            On.IsChecked = true;
            Think.Text = "100";
            updating = false;
            UpdateValues();
        }

        void NameChanged(object sender, TextChangedEventArgs e)
        {
            if (options == null || updating) return;
            string value = Shortcut.Text.Trim();
            customName = value.Length != 0 && value != options.DefaultName;
            Changed();
        }

        void OptionsChanged(object sender, RoutedEventArgs e)
        {
            if (options != null && !updating) UpdateValues();
        }

        void UpdateValues()
        {
            int think;
            int.TryParse(Think.Text, out think);
            options.Think = Math.Max(0, Math.Min(1000, think));
            options.Challenge = On.IsChecked == true;
            options.Extra = Extra.Text.Trim();
            if (options.Order == null || !options.Order.SequenceEqual(prefs.Bots))
            {
                options.Order = prefs.Bots.ToArray();
                Order.ItemsSource = options.Order;
            }
            Changed();
        }

        public void UpdatePreview()
        {
            updating = true;
            if (!customName && !Shortcut.IsKeyboardFocused) Shortcut.Text = options.DefaultName;
            Shortcut.Foreground = (Brush)FindResource(customName ? "Ink" : "Muted");
            Steam.Foreground = (Brush)FindResource(SteamPath != autoSteam ? "Ink" : "Muted");
            FileHint.Text = @".\" + FileName;
            ExtraHint.Visibility = Extra.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
            string command = options.FullCommand(SteamPath);
            if (highlightedCommand != command) Highlight(command);
            Length.Text = Lang.Format("Characters", command.Length) + (command.Length > 900 ? Lang.Text("Long") : "");
            Length.Foreground = (Brush)FindResource(command.Length > 900 ? "Orange" : "Muted");
            updating = false;
        }

        void Highlight(string command)
        {
            highlightedCommand = command;
            Preview.Inlines.Clear();
            foreach (string part in Regex.Split(command, @"(^""[^""]*""|-applaunch\b|\+map\b|\+addbot\b)"))
            {
                if (part.Length == 0) continue;
                var run = new Run(part);
                if (part[0] == '"' || part == "-applaunch") run.Foreground = (Brush)FindResource("Cool");
                else if (part == "+map") run.Foreground = (Brush)FindResource("Orange");
                else if (part == "+addbot") run.Foreground = Brushes.MediumAquamarine;
                Preview.Inlines.Add(run);
            }
        }

        void FitCommand(object sender, SizeChangedEventArgs e)
        {
            // Give the preview any space left after the controls have been measured.
            CommandArea.Height = Math.Max(70, Scroll.ActualHeight - Fields.ActualHeight);
        }

        void CommitThink(object sender, RoutedEventArgs e) { Think.Text = options.Think.ToString(); }
        void DoneClick(object sender, RoutedEventArgs e) { Finished(); }
        void RescanClick(object sender, RoutedEventArgs e) { ScanRequested(true); }
        void ExtractClick(object sender, RoutedEventArgs e) { ExtractRequested(); }

        void Browse(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "Steam (steam.exe)|steam.exe", Title = Lang.Text("SelectSteam") };
            if (File.Exists(SteamPath)) dialog.InitialDirectory = Path.GetDirectoryName(SteamPath);
            if (dialog.ShowDialog(Window.GetWindow(this)) == true)
            {
                Steam.Text = dialog.FileName;
                ScanRequested(false);
            }
        }

        void CopyClick(object sender, RoutedEventArgs e)
        {
            try { Clipboard.SetDataObject(options.FullCommand(SteamPath), true); Notify(Lang.Text("Copied"), false); }
            catch (Exception ex) { Notify(Lang.Text("CopyFailed") + ex.Message, true); }
        }

        void ResetClick(object sender, RoutedEventArgs e)
        {
            SetDefaults();
            ResetOrderClick(sender, e);
        }

        void ResetOrderClick(object sender, RoutedEventArgs e)
        {
            prefs.Bots.Clear();
            prefs.Bots.AddRange(MatchOptions.DefaultBots);
            SaveOrder();
        }

        void SaveOrder()
        {
            UpdateValues();
            try { prefs.SaveBots(); }
            catch (Exception ex) { Notify(Lang.Text("OrderFailed") + ex.Message, true); }
        }

        internal void MoveBot(int from, int to)
        {
            if (from == to || to < 0 || to >= prefs.Bots.Count || from < 0 || from >= prefs.Bots.Count) return;
            string value = prefs.Bots[from];
            prefs.Bots.RemoveAt(from);
            prefs.Bots.Insert(to, value);
            SaveOrder();
        }

        // Accept only a drag that originated in this list.
        Point origin;
        Button pressed;
        string dragging;

        static Button ParentButton(DependencyObject element)
        {
            while (element != null && !(element is Button)) element = VisualTreeHelper.GetParent(element);
            return element as Button;
        }

        void DragStart(object sender, MouseButtonEventArgs e)
        {
            pressed = ParentButton(e.OriginalSource as DependencyObject);
            origin = e.GetPosition(Order);
        }

        void DragMove(object sender, MouseEventArgs e)
        {
            if (pressed == null || e.LeftButton != MouseButtonState.Pressed) { pressed = null; return; }
            Vector delta = e.GetPosition(Order) - origin;
            if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            Button source = pressed;
            pressed = null;
            dragging = (string)source.DataContext;
            source.ReleaseMouseCapture();
            try { DragDrop.DoDragDrop(source, new DataObject("QuickQuake.Bot", dragging), DragDropEffects.Move); }
            finally { dragging = null; }
        }

        void DragOverBot(object sender, DragEventArgs e)
        {
            e.Effects = dragging == null ? DragDropEffects.None : DragDropEffects.Move;
            if (dragging != null) ((Button)sender).BorderBrush = (Brush)FindResource("Orange");
            e.Handled = true;
        }

        void DragLeaveBot(object sender, DragEventArgs e) { ((Button)sender).ClearValue(Border.BorderBrushProperty); }

        void DropBot(object sender, DragEventArgs e)
        {
            DragLeaveBot(sender, e);
            if (dragging != null) MoveBot(prefs.Bots.IndexOf(dragging), prefs.Bots.IndexOf((string)((Button)sender).DataContext));
            e.Handled = true;
        }

        void MoveKey(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers != ModifierKeys.Alt) return;
            var button = ParentButton(e.OriginalSource as DependencyObject);
            if (button == null) return;
            int delta;
            switch (e.SystemKey)
            {
                case Key.Left: delta = -1; break;
                case Key.Right: delta = 1; break;
                case Key.Up: delta = -7; break;
                case Key.Down: delta = 7; break;
                default: return;
            }
            int index = prefs.Bots.IndexOf((string)button.DataContext);
            int to = index + delta;
            MoveBot(index, to);
            Order.UpdateLayout();
            if (to < 0 || to >= prefs.Bots.Count) return;
            var item = Order.ItemContainerGenerator.ContainerFromIndex(to) as FrameworkElement;
            if (item != null) item.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            e.Handled = true;
        }
    }
}
