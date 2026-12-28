// Page du plugin dans SimHub : le CB1 dessiné (cliquable), la couleur de base, les effets et les couleurs du jeu.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace PxnCb1
{
    public class Cb1SettingsControl : UserControl
    {
        static readonly string[] Presets = { "FF0000", "FF6400", "FFC800", "00FF00", "00FFFF", "0000FF", "8000FF", "FF0080", "FFFFFF", "000000" };
        static readonly Brush StateRed = Frozen(Color.FromRgb(0xFF, 0x2A, 0x2A));
        static readonly Brush Outline = Frozen(Color.FromRgb(0x15, 0x17, 0x1A));
        static readonly Brush FrameOff = Frozen(Color.FromRgb(0x3A, 0x3F, 0x46));
        static readonly Brush KnobRim = Frozen(Color.FromRgb(0x55, 0x5B, 0x63));

        readonly Cb1LedsPlugin plugin;
        readonly Dictionary<string, Shape> shapes = new Dictionary<string, Shape>();
        readonly Dictionary<string, Ellipse> badges = new Dictionary<string, Ellipse>();
        readonly Dictionary<string, Brush> caps = new Dictionary<string, Brush>();
        readonly DispatcherTimer timer = new DispatcherTimer();
        TextBlock status, lastCtl, gameStatus, killMark, toggleText;
        Border toggleBox;
        Border preview, baseSwatch;
        Slider speed;
        Cb1SourcePanel source;
        Cb1OverlayPanel overlay;
        StackPanel gamePanel, rulesPanel;
        TextBlock paused;
        Rectangle boxFrame;
        string shownRules;
        static int openTab;                // stays on the same tab when the page is built again
        CheckBox reactive;
        bool dirty;
        DateTime dirtySince;

        Cb1Engine E { get { return plugin.Engine; } }
        Cb1Settings S { get { return plugin.Settings; } }

        public Cb1SettingsControl(Cb1LedsPlugin p)
        {
            plugin = p;
            Loc.Set(S.Lang);
            Content = BuildPage();
            timer.Interval = TimeSpan.FromMilliseconds(80);
            timer.Tick += delegate
            {
                if (IsVisible) Refresh();   // nothing to redraw while another SimHub page is shown
                SaveIfDue();
            };
            Loaded += delegate { timer.Start(); Cb1Overlay.PageOpen = IsVisible; };
            Unloaded += delegate { timer.Stop(); FlushSave(); Cb1Overlay.PageOpen = false; };
            // Another SimHub page shown: an unlocked overlay hides
            IsVisibleChanged += delegate { Cb1Overlay.PageOpen = IsVisible && IsLoaded; };
        }

        void Changed() { dirty = true; dirtySince = DateTime.Now; }
        // A failed save stays pending and is tried again a second later
        void FlushSave() { if (dirty) { dirty = !plugin.Save(); dirtySince = DateTime.Now; } }
        void SaveIfDue() { if (dirty && (DateTime.Now - dirtySince).TotalSeconds > 1) FlushSave(); }

        static SolidColorBrush Frozen(Color c) { SolidColorBrush b = new SolidColorBrush(c); b.Freeze(); return b; }
        static SolidColorBrush BrushOf(int c) { return Frozen(Color.FromRgb((byte)((c >> 16) & 255), (byte)((c >> 8) & 255), (byte)(c & 255))); }
        static SolidColorBrush BrushOf(string hex) { return BrushOf(Cb1Engine.ParseHex(hex)); }

        // ---------- mise en page ----------
        const double PageWidth = 340 + 24 + 600;

        UIElement BuildPage()
        {
            shapes.Clear(); badges.Clear(); caps.Clear(); shownRules = null;
            StackPanel page = new StackPanel { Margin = new Thickness(14) };
            page.Children.Add(BuildHeader());

            // The box on the left, whatever the tab; the tabs go below it in a narrow window
            WrapPanel columns = new WrapPanel();
            columns.Children.Add(BuildLeft());

            StackPanel right = new StackPanel { Width = 600, VerticalAlignment = VerticalAlignment.Top };
            UIElement[] pages = { BuildBoxTab(), BuildGameTab(), overlay = new Cb1OverlayPanel(() => plugin, Changed) };
            string[] names = { Loc.T("tab.box"), Loc.T("game"), Loc.T("ov.header") };
            StackPanel bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            right.Children.Add(bar);
            for (int i = 0; i < pages.Length; i++)
            {
                int n = i;
                RadioButton tab = Cb1Look.Tab(names[i]);
                tab.Checked += delegate { openTab = n; for (int k = 0; k < pages.Length; k++) pages[k].Visibility = k == n ? Visibility.Visible : Visibility.Collapsed; };
                bar.Children.Add(tab);
                right.Children.Add(pages[i]);
                tab.IsChecked = i == openTab;
                if (i != openTab) pages[i].Visibility = Visibility.Collapsed;
            }
            right.Children.Add(new TextBlock { Text = Loc.T("disclaimer"), Opacity = 0.5, Margin = new Thickness(0, 4, 0, 0), FontSize = 11 });
            columns.Children.Add(right);
            page.Children.Add(columns);

            Grid outer = new Grid();
            outer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = PageWidth + 28 });
            outer.Children.Add(page);
            return new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = outer };
        }

        UIElement BuildHeader()
        {
            DockPanel head = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 14) };
            StackPanel titles = new StackPanel();
            Version ver = typeof(Cb1LedsPlugin).Assembly.GetName().Version;
            TextBlock title = new TextBlock { FontSize = 22, FontWeight = FontWeights.Bold };
            title.Inlines.Add(new System.Windows.Documents.Run(Cb1LedsPlugin.Title));
            title.Inlines.Add(new System.Windows.Documents.Run("  v" + ver.Major + "." + ver.Minor + "." + ver.Build) { FontSize = 13, FontWeight = FontWeights.Normal, Foreground = Brushes.Gray });
            titles.Children.Add(title);
            status = new TextBlock { Margin = new Thickness(0, 2, 0, 0), FontSize = 13 };
            titles.Children.Add(status);
            DockPanel.SetDock(titles, Dock.Left);
            head.Children.Add(titles);

            StackPanel tools = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            tools.Children.Add(LinkButton("fb.idea", IdeasUrl));
            tools.Children.Add(LinkButton("fb.rate", PluginUrl));
            ComboBox lang = new ComboBox { Width = 130, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = Loc.T("language").Trim(' ', ':') };
            lang.Items.Add(new ComboBoxItem { Content = Loc.T("auto"), Tag = "auto" });
            for (int i = 0; i < Loc.Codes.Length; i++) lang.Items.Add(new ComboBoxItem { Content = Loc.Names[i], Tag = Loc.Codes[i] });
            lang.SelectedItem = lang.Items.Cast<ComboBoxItem>().FirstOrDefault(x => (string)x.Tag == (S.Lang ?? "auto")) ?? lang.Items[0];
            lang.SelectionChanged += delegate
            {
                ComboBoxItem it = lang.SelectedItem as ComboBoxItem;
                if (it == null || (string)it.Tag == S.Lang) return;
                S.Lang = (string)it.Tag; Changed();
                Loc.Set(S.Lang);
                Cb1Overlay.Touch();   // the overlay redraws its texts in the new language
                Dispatcher.BeginInvoke(new Action(() => { Content = BuildPage(); Refresh(); }));
            };
            tools.Children.Add(lang);
            DockPanel.SetDock(tools, Dock.Right);
            head.Children.Add(tools);
            // Narrow window: the buttons go below the title
            head.SizeChanged += delegate
            {
                bool narrow = head.ActualWidth < 760;
                DockPanel.SetDock(titles, narrow ? Dock.Top : Dock.Left);
                DockPanel.SetDock(tools, narrow ? Dock.Top : Dock.Right);
                tools.Margin = new Thickness(0, narrow ? 8 : 0, 0, 0);
            };
            return head;
        }

        // Left column: the box, always in sight
        UIElement BuildLeft()
        {
            StackPanel left = new StackPanel { Width = 340, Margin = new Thickness(0, 0, 24, 14), VerticalAlignment = VerticalAlignment.Top };
            left.Children.Add(BuildBox());
            StackPanel prevRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 2) };
            preview = new Border { Width = 36, Height = 18, CornerRadius = new CornerRadius(4), BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1) };
            prevRow.Children.Add(preview);
            prevRow.Children.Add(new TextBlock { Text = "  " + Loc.T("shown"), VerticalAlignment = VerticalAlignment.Center, Opacity = 0.8, FontSize = 11.5 });
            left.Children.Add(prevRow);
            // Bandeau visible quand une réaction « Bascule » est allumée
            DockPanel tp = new DockPanel();
            Button off = new Button { Content = Loc.T("toggleOff"), Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            off.Click += delegate { E.ClearToggles(); };
            DockPanel.SetDock(off, Dock.Right);
            tp.Children.Add(off);
            toggleText = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.White, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center };
            tp.Children.Add(toggleText);
            toggleBox = new Border { Background = BrushOf("#8A2A12"), CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 6, 8, 6), Margin = new Thickness(0, 4, 0, 4), Visibility = Visibility.Collapsed, Child = tp };
            left.Children.Add(toggleBox);
            left.Children.Add(Cb1Look.Note(Loc.T("reactHelp")));
            left.Children.Add(Cb1Look.Note(Loc.T("legend")));
            lastCtl = new TextBlock { Opacity = 0.8, FontSize = 11.5, TextWrapping = TextWrapping.Wrap };
            left.Children.Add(lastCtl);
            return left;
        }

        // Tab 1: base colour, button reactions, effects source
        UIElement BuildBoxTab()
        {
            StackPanel tab = new StackPanel();

            StackPanel colors = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            baseSwatch = new Border { Width = 46, Height = 28, CornerRadius = new CornerRadius(5), BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center };
            Button pick = Cb1Look.Button(Loc.T("pickShort"));
            pick.Margin = new Thickness(8, 0, 14, 0);
            pick.Click += delegate { int c; if (PickColor((S.R << 16) | (S.G << 8) | S.B, out c)) SetBase(c); };
            colors.Children.Add(baseSwatch);
            colors.Children.Add(pick);
            WrapPanel presets = PresetRow(SetBase);
            presets.Margin = new Thickness(0, 5, 0, 0);
            presets.VerticalAlignment = VerticalAlignment.Center;
            colors.Children.Add(presets);

            Slider bright = new Slider { Minimum = 0, Maximum = 8, TickFrequency = 1, IsSnapToTickEnabled = true, TickPlacement = System.Windows.Controls.Primitives.TickPlacement.BottomRight, Value = S.Bright };
            bright.ValueChanged += delegate { S.Bright = (int)bright.Value; Changed(); };
            ComboBox effect = new ComboBox { Width = 200, HorizontalAlignment = HorizontalAlignment.Left };
            foreach (string fx in Cb1Engine.Effects) effect.Items.Add(new ComboBoxItem { Content = Loc.T("fx." + fx), Tag = fx });
            effect.SelectedItem = effect.Items.Cast<ComboBoxItem>().FirstOrDefault(x => (string)x.Tag == S.Effect) ?? effect.Items[0];
            effect.SelectionChanged += delegate
            {
                ComboBoxItem it = effect.SelectedItem as ComboBoxItem;
                if (it == null) return;
                S.Effect = (string)it.Tag; speed.IsEnabled = S.Effect != "Fixe"; Changed();
            };
            speed = new Slider { Minimum = 1, Maximum = 10, TickFrequency = 1, IsSnapToTickEnabled = true, Value = S.Speed, IsEnabled = S.Effect != "Fixe" };
            speed.ValueChanged += delegate { S.Speed = (int)speed.Value; Changed(); };
            tab.Children.Add(Cb1Look.Card(Loc.T("baseColor"), null, colors,
                Cb1Look.Row(Loc.T("brightness"), bright), Cb1Look.Row(Loc.T("effect"), effect), Cb1Look.Row(Loc.T("speed"), speed)));

            reactive = new CheckBox { Content = Loc.T("reactOn"), IsChecked = S.Reactive, Margin = new Thickness(0, 0, 0, 6) };
            reactive.Checked += delegate { S.Reactive = true; Changed(); };
            reactive.Unchecked += delegate { S.Reactive = false; E.ClearToggles(); Changed(); };
            rulesPanel = new StackPanel();
            tab.Children.Add(Cb1Look.Card(Loc.T("reactions"), null, reactive, rulesPanel));

            source = new Cb1SourcePanel(() => plugin, Changed);
            tab.Children.Add(Cb1Look.Card(Loc.T("source"), null, source));
            return tab;
        }

        // Tab 2: game colours
        static readonly string[] RaceOptions = { "GStart", "GPit", "GSpot" };

        UIElement BuildGameTab()
        {
            StackPanel tab = new StackPanel();
            paused = new TextBlock { Text = Loc.T("paused"), TextWrapping = TextWrapping.Wrap, Foreground = BrushOf("#E8A23A"), Margin = new Thickness(0, 0, 0, 8), Visibility = Visibility.Collapsed };
            tab.Children.Add(paused);
            // Greyed out when the SimHub device alone drives the CB1
            gamePanel = new StackPanel();
            tab.Children.Add(gamePanel);

            CheckBox gameOn = new CheckBox { Content = Loc.T("gameOn"), IsChecked = S.GameOn, Margin = new Thickness(0, 0, 0, 6) };
            gameOn.Checked += delegate { S.GameOn = true; Changed(); };
            gameOn.Unchecked += delegate { S.GameOn = false; Changed(); };
            DockPanel demoRow = new DockPanel { LastChildFill = true };
            Button demo = Cb1Look.Button(Loc.T("demo"));
            demo.Click += delegate { E.StartDemo(null); };
            DockPanel.SetDock(demo, Dock.Left);
            demoRow.Children.Add(demo);
            gameStatus = new TextBlock { Opacity = 0.8, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            demoRow.Children.Add(gameStatus);
            gamePanel.Children.Add(Cb1Look.Card(Loc.T("game"), Loc.T("layers"), gameOn, demoRow, Cb1Look.Note(Loc.T("gameHelp"))));

            List<UIElement> race = new List<UIElement>(), car = new List<UIElement>();
            string[] flags = null;
            foreach (string[] opt in Cb1Engine.GameColorKeys)
            {
                if (opt[0] == "GFlags") flags = opt;
                else (RaceOptions.Contains(opt[0]) ? race : car).Add(GameRow(opt));
            }
            gamePanel.Children.Add(Cb1Look.Card(Loc.T("g.race"), null, race.ToArray()));
            gamePanel.Children.Add(Cb1Look.Card(Loc.T("GFlags"), Loc.T("flagsHelp"), FlagRows(flags)));
            gamePanel.Children.Add(Cb1Look.Card(Loc.T("g.car"), null, car.ToArray()));
            return tab;
        }

        CheckBox OptionBox(string key, string text)
        {
            System.Reflection.FieldInfo f = typeof(Cb1Settings).GetField(key);
            CheckBox cb = new CheckBox { Content = text, IsChecked = (bool)f.GetValue(S), VerticalAlignment = VerticalAlignment.Center };
            cb.Checked += delegate { f.SetValue(S, true); Changed(); };
            cb.Unchecked += delegate { f.SetValue(S, false); Changed(); };
            return cb;
        }

        // Two-tone for the flags that alternate between two colours
        Brush SignalBrush(string colorKey)
        {
            SolidColorBrush b = BrushOf(E.GetColor(colorKey));
            if (colorKey != "FlagBlack" && colorKey != "Checkered") return b;
            Color other = colorKey == "FlagBlack" ? Colors.White : Colors.Black;
            LinearGradientBrush two = new LinearGradientBrush(new GradientStopCollection { new GradientStop(b.Color, 0), new GradientStop(b.Color, 0.5), new GradientStop(other, 0.5), new GradientStop(other, 1) }, new Point(0, 0), new Point(1, 1));
            two.Freeze();
            return two;
        }

        // demo: what ▶ shows, also shown once a new colour is picked
        Button ColorButton(string colorKey, string demo)
        {
            Button sw = Cb1Look.Swatch(22, SignalBrush(colorKey), Loc.T("c." + colorKey));
            sw.Click += delegate
            {
                int c;
                if (!PickColor(Cb1Engine.ParseHex(E.GetColor(colorKey)), out c)) return;
                E.SetColor(colorKey, c); sw.Background = SignalBrush(colorKey); Changed(); E.StartDemo(demo);
            };
            return sw;
        }

        // Une option de jeu : case à cocher, pastilles de couleur réglables (nommées s'il y en a plusieurs), bouton ▶ pour l'essayer.
        UIElement GameRow(string[] opt)
        {
            string key = opt[0];
            DockPanel dp = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
            StackPanel tools = new StackPanel { Orientation = Orientation.Horizontal };
            for (int i = 1; i < opt.Length; i++)
            {
                if (opt.Length > 2) tools.Children.Add(new TextBlock { Text = Loc.T("c." + opt[i]), FontSize = 11.5, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 6, 0) });
                tools.Children.Add(ColorButton(opt[i], opt.Length > 2 ? "c." + opt[i] : key));
            }
            Button play = Cb1Look.Play(() => E.StartDemo(key));
            play.Margin = new Thickness(10, 0, 0, 0);
            tools.Children.Add(play);
            DockPanel.SetDock(tools, Dock.Right);
            dp.Children.Add(tools);
            CheckBox box = OptionBox(key, Loc.T(key));
            if (key != "GShift") { dp.Children.Add(box); return dp; }
            dp.Children.Add(Cb1Look.WithHelp(box, Loc.T("shiftHelp")));
            StackPanel both = new StackPanel();
            both.Children.Add(dp);
            both.Children.Add(ShiftRow(box));
            return both;
        }

        // When the shift light comes on; greyed out while the option is off
        UIElement ShiftRow(CheckBox option)
        {
            DockPanel row = new DockPanel { Margin = new Thickness(26, 0, 0, 5), IsEnabled = S.GShift };
            TextBlock text = new TextBlock { Width = 215, FontSize = 11.5, Opacity = 0.8, VerticalAlignment = VerticalAlignment.Center };
            Slider at = new Slider { Minimum = Cb1Engine.ShiftMin, Maximum = Cb1Engine.ShiftMax, TickFrequency = 1, IsSnapToTickEnabled = true, SmallChange = 1, LargeChange = 1, VerticalAlignment = VerticalAlignment.Center };
            at.Value = Math.Max(Cb1Engine.ShiftMin, Math.Min(Cb1Engine.ShiftMax, S.ShiftPercent));
            text.Text = Loc.F("shiftAt", (int)at.Value);
            at.ValueChanged += delegate { S.ShiftPercent = (int)Math.Round(at.Value); text.Text = Loc.F("shiftAt", S.ShiftPercent); Changed(); };
            option.Checked += delegate { row.IsEnabled = true; };
            option.Unchecked += delegate { row.IsEnabled = false; };
            DockPanel.SetDock(text, Dock.Left);
            row.Children.Add(text);
            row.Children.Add(at);
            return row;
        }

        // One line per flag: colour, name, ▶; in two columns
        UIElement[] FlagRows(string[] opt)
        {
            CheckBox on = OptionBox(opt[0], Loc.T("flagsOn"));
            on.Margin = new Thickness(0, 0, 0, 6);

            System.Windows.Controls.Primitives.UniformGrid grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Margin = new Thickness(-12, 0, -12, 0) };
            for (int i = 1; i < opt.Length; i++)
            {
                string demo = "c." + opt[i];
                DockPanel row = new DockPanel { Margin = new Thickness(12, 3, 12, 3) };
                Button sw = ColorButton(opt[i], demo);
                DockPanel.SetDock(sw, Dock.Left);
                row.Children.Add(sw);
                Button play = Cb1Look.Play(() => E.StartDemo(demo));
                DockPanel.SetDock(play, Dock.Right);
                row.Children.Add(play);
                row.Children.Add(new TextBlock { Text = Loc.T("f." + opt[i]), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) });
                grid.Children.Add(row);
            }
            // Last cell: all the flags one after the other (indented like the names)
            DockPanel last = new DockPanel { Margin = new Thickness(12, 3, 12, 3) };
            Button all = Cb1Look.Play(() => E.StartDemo(opt[0]));
            DockPanel.SetDock(all, Dock.Right);
            last.Children.Add(all);
            last.Children.Add(new TextBlock { Text = Loc.T("f.all"), Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(32, 0, 0, 0) });
            grid.Children.Add(last);
            return new UIElement[] { on, grid };
        }

        // The reactions set on the box; built again only when one changes (Refresh runs 12 times a second)
        void RefreshRules()
        {
            List<Cb1Rule> rules = new List<Cb1Rule>();
            lock (E.Lock) foreach (Cb1Rule r in S.Rules) rules.Add(new Cb1Rule { Id = r.Id, Color = r.Color, Action = r.Action });
            string now = string.Join("|", rules.Select(r => r.Id + "," + r.Color + "," + r.Action));
            if (now == shownRules) return;
            shownRules = now;
            rulesPanel.Children.Clear();
            if (rules.Count == 0) rulesPanel.Children.Add(Cb1Look.Note(Loc.T("noRules")));
            foreach (Cb1Rule r in rules)
            {
                Cb1Control c = Cb1Layout.Find(r.Id);
                DockPanel row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
                Ellipse dot = new Ellipse { Width = 14, Height = 14, Fill = BrushOf(r.Color), Stroke = Brushes.Gray, StrokeThickness = 1, VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(dot, Dock.Left);
                row.Children.Add(dot);
                if (c != null)
                {
                    string id = r.Id;
                    Button edit = Cb1Look.Button(Loc.T("edit"));
                    edit.Padding = new Thickness(10, 2, 10, 3);
                    edit.Click += delegate { OpenEditor(id); };
                    DockPanel.SetDock(edit, Dock.Right);
                    row.Children.Add(edit);
                }
                TextBlock text = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 8, 0), TextTrimming = TextTrimming.CharacterEllipsis };
                text.Inlines.Add(new System.Windows.Documents.Run(c == null ? r.Id : Loc.Control(c)) { FontWeight = FontWeights.SemiBold });
                text.Inlines.Add(new System.Windows.Documents.Run("   " + Loc.T("a." + r.Action)));
                row.Children.Add(text);
                rulesPanel.Children.Add(row);
            }
        }

        static TextBlock Label(string text) { return new TextBlock { Text = text, Margin = new Thickness(0, 8, 0, 2) }; }

        WrapPanel PresetRow(Action<int> onPick)
        {
            WrapPanel w = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
            foreach (string p in Presets)
            {
                int c = Cb1Engine.ParseHex(p);
                Button b = Cb1Look.Swatch(24, BrushOf(c), Loc.T("p." + p));
                b.Margin = new Thickness(0, 0, 5, 5);
                b.Click += delegate { onPick(c); };
                w.Children.Add(b);
            }
            return w;
        }

        // The plugin's discussion and page on OverTake, opened in the user's browser. Nothing is sent by the plugin.
        const string IdeasUrl = "https://www.overtake.gg/threads/303083/", PluginUrl = "https://www.overtake.gg/downloads/89761/";

        static Button LinkButton(string key, string url)
        {
            Button b = Cb1Look.Button(Loc.T(key));
            b.ToolTip = Loc.T(key + "Tip");
            b.Margin = new Thickness(0, 0, 8, 0);
            b.Click += delegate { try { System.Diagnostics.Process.Start(url); } catch { } };   // no default browser
            return b;
        }

        void SetBase(int c)
        {
            S.R = (c >> 16) & 255; S.G = (c >> 8) & 255; S.B = c & 255;
            Changed();
        }

        public static bool PickColor(int start, out int result)
        {
            result = start;
            using (System.Windows.Forms.ColorDialog d = new System.Windows.Forms.ColorDialog())
            {
                d.FullOpen = true;
                d.Color = System.Drawing.Color.FromArgb((start >> 16) & 255, (start >> 8) & 255, start & 255);
                if (d.ShowDialog() != System.Windows.Forms.DialogResult.OK) return false;
                result = (d.Color.R << 16) | (d.Color.G << 8) | d.Color.B;
                return true;
            }
        }

        // ---------- le boîtier dessiné ----------
        Canvas BuildBox()
        {
            Canvas cv = new Canvas { Width = 340, Height = 452, Margin = new Thickness(0, 0, 0, 4) };
            Brush panelLine = BrushOf("#2D6CDF");
            boxFrame = new Rectangle { Width = 340, Height = 452, RadiusX = 24, RadiusY = 24, Fill = BrushOf("#202327"), Stroke = FrameOff, StrokeThickness = 3 };
            cv.Children.Add(Place(boxFrame, 0, 0));
            cv.Children.Add(Place(Panel(166, 82, panelLine), 12, 12));     // molettes
            cv.Children.Add(Place(Panel(166, 250, panelLine), 12, 104));   // 8 boutons
            cv.Children.Add(Place(Panel(138, 88, panelLine), 190, 104));   // plaque
            cv.Children.Add(Place(Panel(138, 172, panelLine), 190, 202));  // ESC / ENTER / joystick
            cv.Children.Add(Text("CB1 LEDs", 259, 140, 15, 0.35, FontWeights.Bold));
            cv.Children.Add(Text("ABS", 52, 72, 10, 0.8, FontWeights.Bold));
            cv.Children.Add(Text("TC", 138, 72, 10, 0.8, FontWeights.Bold));
            cv.Children.Add(Place(new Ellipse { Width = 46, Height = 46, Fill = BrushOf("#111315"), Stroke = KnobRim, StrokeThickness = 2, IsHitTestVisible = false }, 233, 295));
            cv.Children.Add(Text("JOYSTICK", 259, 377, 9, 0.6, FontWeights.Normal));
            for (int i = 0; i < 4; i++)
            {
                double x = 44 + i * 78;
                cv.Children.Add(Place(new Ellipse { Width = 22, Height = 22, Fill = BrushOf("#B9BEC4"), Stroke = BrushOf("#6B7178"), StrokeThickness = 1.5, IsHitTestVisible = false }, x - 11, 403));
                cv.Children.Add(Text(Loc.F("num", i + 1), x, 430, 9, 0.6, FontWeights.Normal));
            }

            foreach (Cb1Control c in Cb1Layout.Controls)
            {
                Shape s = MakeShape(c);
                caps[c.Id] = s.Fill;
                s.Cursor = Cursors.Hand;
                s.ToolTip = Loc.Control(c);
                string id = c.Id;
                s.MouseLeftButtonUp += delegate { OpenEditor(id); };
                shapes[c.Id] = s;
                cv.Children.Add(s);
                if (c.Shape == "kill")
                {
                    killMark = Text("▼", c.X, c.Y - 13, 18, 1, FontWeights.Bold);
                    cv.Children.Add(killMark);
                }
                if (c.Shape == "round") cv.Children.Add(Text(c.Id, c.X, c.Y + c.Size + 2, 10, 0.85, FontWeights.Bold));
                if (c.Shape == "big") cv.Children.Add(Text("ENGINE\nSTART", c.X, c.Y - 10, 10, 1, FontWeights.Bold));

                // Pastille : la commande a une réaction (dans la couleur de la réaction)
                double bx, by;
                if (c.Shape == "kill") { bx = c.X + 14; by = c.Y - 33; }
                else if (c.Shape.StartsWith("arrow")) { bx = c.X + c.Size; by = c.Y - c.Size; }
                else { bx = c.X + c.Size * 0.72; by = c.Y - c.Size * 0.72; }
                Ellipse badge = new Ellipse { Width = 11, Height = 11, Stroke = Brushes.White, StrokeThickness = 1.5, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
                cv.Children.Add(Place(badge, bx - 5.5, by - 5.5));
                badges[c.Id] = badge;
            }
            return cv;
        }

        static Rectangle Panel(double w, double h, Brush line)
        {
            return new Rectangle { Width = w, Height = h, RadiusX = 12, RadiusY = 12, Stroke = line, StrokeThickness = 2, Fill = BrushOf("#26292E") };
        }

        static UIElement Place(UIElement e, double x, double y) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); return e; }

        static TextBlock Text(string s, double cx, double y, double size, double opacity, FontWeight weight)
        {
            TextBlock t = new TextBlock { Text = s, Width = 90, TextAlignment = TextAlignment.Center, FontSize = size, Foreground = Brushes.White, Opacity = opacity, FontWeight = weight, IsHitTestVisible = false };
            Canvas.SetLeft(t, cx - 45); Canvas.SetTop(t, y);
            return t;
        }

        static Shape MakeShape(Cb1Control c)
        {
            Brush fill = BrushOf(c.Cap);
            double x = c.X, y = c.Y, s = c.Size;
            switch (c.Shape)
            {
                case "round":
                case "big":
                case "knob":
                    {
                        Ellipse e = new Ellipse { Width = s * 2, Height = s * 2, Fill = fill, StrokeThickness = c.Shape == "knob" ? 2 : 1.5, Stroke = c.Shape == "knob" ? KnobRim : Outline };
                        Canvas.SetLeft(e, x - s); Canvas.SetTop(e, y - s);
                        return e;
                    }
                case "kill":
                    {
                        Rectangle r = new Rectangle { Width = 28, Height = 66, RadiusX = 5, RadiusY = 5, Fill = fill, Opacity = 0.9, StrokeThickness = 1.5, Stroke = Outline };
                        Canvas.SetLeft(r, x - 14); Canvas.SetTop(r, y - 33);
                        return r;
                    }
                default:
                    {
                        Polygon p = new Polygon { Fill = fill, StrokeThickness = 1.5, Stroke = Outline };
                        double a = s, b = s * 0.75;
                        if (c.Shape == "arrowL") p.Points = new PointCollection { new Point(x - a, y), new Point(x + b, y - a), new Point(x + b, y + a) };
                        else if (c.Shape == "arrowR") p.Points = new PointCollection { new Point(x + a, y), new Point(x - b, y - a), new Point(x - b, y + a) };
                        else if (c.Shape == "arrowU") p.Points = new PointCollection { new Point(x, y - a), new Point(x - a, y + b), new Point(x + a, y + b) };
                        else p.Points = new PointCollection { new Point(x, y + a), new Point(x - a, y - b), new Point(x + a, y - b) };
                        return p;
                    }
            }
        }

        // ---------- mise à jour régulière ----------
        void Refresh()
        {
            if (E == null || status == null) return;
            bool on = E.Connected;
            status.Text = Loc.T(on ? "connected" : "notfound");
            status.Foreground = on ? BrushOf("#3CC46B") : BrushOf("#E8584F");

            source.Refresh();
            overlay.Refresh();
            bool deviceOnly = S.LedSource == Cb1Engine.SrcDevice;
            gamePanel.IsEnabled = !deviceOnly;
            paused.Visibility = deviceOnly ? Visibility.Visible : Visibility.Collapsed;
            reactive.IsEnabled = !deviceOnly;

            baseSwatch.Background = BrushOf((S.R << 16) | (S.G << 8) | S.B);
            int shown = E.ShownColor;
            preview.Background = shown < 0 ? Brushes.Transparent : BrushOf(shown);
            boxFrame.Stroke = shown <= 0 ? FrameOff : preview.Background;   // the drawing lights up like the real box

            string[] toggled = E.ActiveToggles();
            bool blinkOn = DateTime.Now.Millisecond < 500;
            if (toggled.Length == 0) toggleBox.Visibility = Visibility.Collapsed;
            else
            {
                toggleText.Text = Loc.F("toggleOn", string.Join(", ", toggled.Select(id => { Cb1Control tc = Cb1Layout.Find(id); return tc == null ? id : Loc.Control(tc); })));
                toggleBox.Visibility = Visibility.Visible;
            }

            foreach (Cb1Control c in Cb1Layout.Controls)
            {
                Shape s = shapes[c.Id];
                // Blanc : appuyé (bouton, joystick, appui de molette) ou cran de molette.
                // Contour rouge : bouton à accrochage enclenché, position actuelle d'un interrupteur.
                bool white = false, red = false;
                switch (c.Kind)
                {
                    case CtlKind.Pulse: white = E.SeenRecently(c.Id, 0.35); break;
                    case CtlKind.Button:
                    case CtlKind.Hat: white = E.IsOn(c) || E.SeenRecently(c.Id, 0.15); break;
                    default: red = E.IsOn(c); break;
                }
                s.Fill = white ? Brushes.White : caps[c.Id];
                if (red) { s.Stroke = StateRed; s.StrokeThickness = 4; }
                else { s.Stroke = c.Shape == "knob" ? KnobRim : Outline; s.StrokeThickness = c.Shape == "knob" ? 2 : 1.5; }
                if (c.Kind == CtlKind.Flip && killMark != null) killMark.Text = red ? "▲" : "▼";

                Cb1Rule rule = E.GetRule(c.Id);
                Ellipse badge = badges[c.Id];
                if (rule == null) badge.Visibility = Visibility.Collapsed;
                else
                {
                    badge.Fill = BrushOf(rule.Color);
                    // une bascule allumée fait clignoter sa pastille
                    badge.Visibility = toggled.Contains(c.Id) && !blinkOn ? Visibility.Hidden : Visibility.Visible;
                }
            }

            Cb1Control last = Cb1Layout.Find(E.LastControl);
            lastCtl.Text = Loc.T("lastCtl") + (last == null ? Loc.T("lastNone") : Loc.Control(last));

            RefreshRules();

            if (E.DemoRunning) gameStatus.Text = Loc.T("demoRunning");
            else
            {
                GameSnap g = E.CurrentGame();
                if (g == null) gameStatus.Text = Loc.T("waitSimhub");
                else if (g.Launched) gameStatus.Text = Loc.T("gameDetected") + g.Game;
                else gameStatus.Text = string.IsNullOrEmpty(g.Game) ? Loc.T("noGame") : Loc.F("noGameLast", g.Game);
            }
        }

        // ---------- fenêtre de réglage d'une commande ----------
        void OpenEditor(string id)
        {
            Cb1Control c = Cb1Layout.Find(id);
            if (c == null) return;
            Cb1Rule existing = E.GetRule(id);
            Cb1Rule work = new Cb1Rule { Id = id, Color = existing != null ? existing.Color : "FF0000", Action = existing != null ? existing.Action : "Flash" };

            Window w = new Window { Title = Loc.T("ed.title") + Loc.Control(c), SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false };
            Window owner = Window.GetWindow(this);
            if (owner != null) w.Owner = owner;
            StackPanel sp = new StackPanel { Margin = new Thickness(16), Width = 380 };
            sp.Children.Add(new TextBlock { Text = Loc.Control(c), FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 10), TextWrapping = TextWrapping.Wrap });

            if (c.Kind == CtlKind.Flip)
            {
                sp.Children.Add(new TextBlock { Text = Loc.T("ed.killNote"), TextWrapping = TextWrapping.Wrap, Opacity = 0.75, Margin = new Thickness(0, 0, 0, 6) });
                Button fix = new Button { Content = Loc.T("ed.killFix"), HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(0, 0, 0, 8) };
                fix.Click += delegate { E.FlipCorrect(id); Changed(); };
                sp.Children.Add(fix);
            }

            sp.Children.Add(Label(Loc.T("ed.color")));
            StackPanel crow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            Border sw = new Border { Width = 46, Height = 28, CornerRadius = new CornerRadius(5), BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1), Background = BrushOf(work.Color) };
            Button pick = new Button { Content = Loc.T("pickShort"), Margin = new Thickness(10, 0, 0, 0), Padding = new Thickness(10, 3, 10, 3) };
            Action<int> setColor = col => { work.Color = col.ToString("X6"); sw.Background = BrushOf(col); };
            pick.Click += delegate { int col; if (PickColor(Cb1Engine.ParseHex(work.Color), out col)) setColor(col); };
            crow.Children.Add(sw);
            crow.Children.Add(pick);
            sp.Children.Add(crow);
            sp.Children.Add(PresetRow(setColor));

            sp.Children.Add(Label(Loc.T("ed.anim")));
            ComboBox act = new ComboBox();
            foreach (string a in Cb1Engine.Actions) act.Items.Add(new ComboBoxItem { Content = Loc.T("a." + a), Tag = a });
            act.SelectedItem = act.Items.Cast<ComboBoxItem>().FirstOrDefault(x => (string)x.Tag == work.Action) ?? act.Items[0];
            TextBlock help = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = 0.75, Margin = new Thickness(0, 6, 0, 0), MinHeight = 34 };
            Action updateHelp = () =>
            {
                ComboBoxItem it = act.SelectedItem as ComboBoxItem;
                if (it == null) return;
                work.Action = (string)it.Tag;
                help.Text = Loc.T("h." + work.Action);
            };
            act.SelectionChanged += delegate { updateHelp(); };
            updateHelp();
            sp.Children.Add(act);
            sp.Children.Add(help);

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
            Button test = new Button { Content = Loc.T("ed.test"), Padding = new Thickness(12, 4, 12, 4) };
            Button save = new Button { Content = Loc.T("ed.save"), Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(8, 0, 0, 0), IsDefault = true };
            Button del = new Button { Content = Loc.T("ed.delete"), Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(8, 0, 0, 0), IsEnabled = existing != null };
            Button cancel = new Button { Content = Loc.T("ed.cancel"), Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(8, 0, 0, 0), IsCancel = true };
            test.Click += delegate { E.TestRule(new Cb1Rule { Id = id, Color = work.Color, Action = work.Action }); };
            save.Click += delegate { E.SetRule(work); Changed(); FlushSave(); w.Close(); };
            del.Click += delegate { E.RemoveRule(id); Changed(); FlushSave(); w.Close(); };
            btns.Children.Add(test); btns.Children.Add(save); btns.Children.Add(del); btns.Children.Add(cancel);
            sp.Children.Add(btns);
            w.Content = sp;
            w.ShowDialog();
        }

        internal static SolidColorBrush Brush(string hex) { return BrushOf(hex); }
    }

    // "Effects source" choice and the SimHub device's state. Used on the plugin page and in the
    // CB1 Cockpit LEDs tab of the PXN CB1 device in SimHub.
    public class Cb1SourcePanel : StackPanel
    {
        readonly Func<Cb1LedsPlugin> plugin;
        readonly Action changed;
        readonly ComboBox combo;
        readonly TextBlock help, state;
        bool syncing;
        int loadedState = -2;              // Cb1DeviceDefinition.LoadedInSimHub, cached
        DateTime loadedChecked = DateTime.MinValue;

        public Cb1SourcePanel(Func<Cb1LedsPlugin> plugin, Action changed)
        {
            this.plugin = plugin;
            this.changed = changed;
            combo = new ComboBox { Width = 300, HorizontalAlignment = HorizontalAlignment.Left };
            foreach (string src in Cb1Engine.Sources) combo.Items.Add(new ComboBoxItem { Content = Loc.T("src." + src), Tag = src });
            combo.SelectionChanged += delegate { OnPicked(); };
            Children.Add(combo);
            help = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 480, HorizontalAlignment = HorizontalAlignment.Left, Opacity = 0.7, Margin = new Thickness(0, 4, 0, 2), FontSize = 11.5 };
            Children.Add(help);
            state = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 480, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 2, 0, 4), FontSize = 11.5 };
            Children.Add(state);
            Refresh();
        }

        void OnPicked()
        {
            if (syncing) return;
            Cb1LedsPlugin p = plugin();
            ComboBoxItem it = combo.SelectedItem as ComboBoxItem;
            if (p == null || p.Settings == null || it == null || (string)it.Tag == p.Settings.LedSource) return;
            p.Settings.LedSource = (string)it.Tag;
            // A lit toggle reaction would otherwise come back when switching back from "device only"
            if (p.Settings.LedSource == Cb1Engine.SrcDevice && p.Engine != null) p.Engine.ClearToggles();
            changed();
            Refresh();
        }

        // Follows a change made on the other page, and updates the SimHub device's state.
        public void Refresh()
        {
            Cb1LedsPlugin p = plugin();
            IsEnabled = p != null && p.Settings != null;
            if (!IsEnabled) return;
            string src = p.Settings.LedSource;
            ComboBoxItem cur = combo.SelectedItem as ComboBoxItem;
            if (cur == null || (string)cur.Tag != src)
            {
                syncing = true;
                combo.SelectedItem = combo.Items.Cast<ComboBoxItem>().FirstOrDefault(x => (string)x.Tag == src);
                syncing = false;
            }
            help.Text = Loc.T("srcHelp." + src);

            int c;
            string text, color = "#E8A23A";
            if (Cb1SimHubFeed.TryGet(out c))
            {
                text = c == 0 ? Loc.T("sh.dark") : Loc.F("sh.live", "#" + c.ToString("X6"));
                color = "#3CC46B";
            }
            else if (Cb1SimHubFeed.DeviceAdded) text = Loc.T(Cb1SimHubFeed.AttachFailed ? "sh.fail" : "sh.idle");
            else
            {
                if ((DateTime.Now - loadedChecked).TotalSeconds > 2)
                {
                    loadedChecked = DateTime.Now;
                    // Also catches a SimHub too old for the device API (fails when the method is compiled)
                    try { loadedState = Cb1DeviceDefinition.LoadedInSimHub(p.PluginManager); } catch { loadedState = -1; }
                }
                if (loadedState == 1) text = Loc.T("sh.add");
                else if (Cb1DeviceDefinition.DeployFailed) text = Loc.T("sh.noWrite");
                else if (loadedState == 0 || Cb1DeviceDefinition.WrittenThisSession) text = Loc.T("sh.restart");
                else text = Loc.T("sh.unknown");
            }
            state.Text = text;
            state.Foreground = Cb1SettingsControl.Brush(color);
            state.Opacity = src == Cb1Engine.SrcPlugin ? 0.6 : 1;
        }
    }

    // Tab of the PXN CB1 device in SimHub › Devices.
    public class Cb1DeviceTab : UserControl
    {
        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        Action refresh;
        int builtLang;

        public Cb1DeviceTab()
        {
            Build();
            // SimHub keeps this tab: rebuilt when the language is changed on the plugin page
            timer.Tick += delegate { if (builtLang != Loc.Current) Build(); else refresh(); };
            Loaded += delegate { timer.Start(); };
            Unloaded += delegate { timer.Stop(); };
        }

        void Build()
        {
            builtLang = Loc.Current;
            StackPanel sp = new StackPanel { Margin = new Thickness(14) };
            sp.Children.Add(new TextBlock { Text = Cb1LedsPlugin.Title, FontSize = 18, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 6) });
            TextBlock missing = new TextBlock { Text = Loc.T("devTabNoPlugin"), TextWrapping = TextWrapping.Wrap, MaxWidth = 480, HorizontalAlignment = HorizontalAlignment.Left, Foreground = Cb1SettingsControl.Brush("#E8584F"), Margin = new Thickness(0, 0, 0, 6) };
            sp.Children.Add(missing);
            sp.Children.Add(new TextBlock { Text = Loc.T("devTabIntro"), TextWrapping = TextWrapping.Wrap, MaxWidth = 480, HorizontalAlignment = HorizontalAlignment.Left, Opacity = 0.8, Margin = new Thickness(0, 0, 0, 10) });
            sp.Children.Add(new TextBlock { Text = Loc.T("source").ToUpperInvariant(), FontWeight = FontWeights.Bold, FontSize = 13, Margin = new Thickness(0, 0, 0, 6), Opacity = 0.9 });
            // Always the running plugin: SimHub keeps this tab across plugin reloads
            Cb1SourcePanel panel = new Cb1SourcePanel(() => Cb1LedsPlugin.Current, delegate
            {
                Cb1LedsPlugin p = Cb1LedsPlugin.Current;
                if (p != null) p.Save();
            });
            sp.Children.Add(panel);
            Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = sp };

            refresh = () =>
            {
                missing.Visibility = Cb1LedsPlugin.Current == null ? Visibility.Visible : Visibility.Collapsed;
                panel.Refresh();
            };
            refresh();
        }
    }
}
