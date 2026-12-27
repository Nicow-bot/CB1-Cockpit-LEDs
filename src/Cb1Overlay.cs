// On-screen overlay: the CB1 drawn in a small always-on-top window, with the user's labels next to each control
// (one label set per game, picked from the game SimHub detects). It runs on its own UI thread so that it never
// waits for SimHub's window, never takes the focus from the game and lets clicks through once locked.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace PxnCb1
{
    public static class Cb1Overlay
    {
        // Always, a few seconds after each press, while a control is held, a control shows / hides it.
        public static readonly string[] Modes = { "Always", "Press", "Hold", "Toggle" };

        static readonly object gate = new object();
        static Thread thread;
        static Dispatcher dispatcher;
        static int revision;

        // Bumped by the plugin page when labels or display options change: the overlay redraws itself.
        public static int Revision { get { return Thread.VolatileRead(ref revision); } }
        public static void Touch() { Interlocked.Increment(ref revision); }

        // True while the plugin page is shown in SimHub: the only time an unlocked overlay is visible (to place it).
        static volatile bool pageOpen;
        public static bool PageOpen { get { return pageOpen; } set { pageOpen = value; } }

        public static void Start()
        {
            lock (gate)
            {
                if (thread != null) return;
                ManualResetEvent ready = new ManualResetEvent(false);
                thread = new Thread(() =>
                {
                    try
                    {
                        dispatcher = Dispatcher.CurrentDispatcher;
                        // An exception on this thread would otherwise close SimHub
                        dispatcher.UnhandledException += (s, ev) => { ev.Handled = true; };
                        new Cb1OverlayWindow();
                        ready.Set();
                        Dispatcher.Run();
                    }
                    catch { ready.Set(); }
                });
                thread.SetApartmentState(ApartmentState.STA);
                thread.IsBackground = true;
                thread.Name = "CB1 overlay";
                thread.Start();
                ready.WaitOne(3000);
            }
        }

        public static void Stop()
        {
            Thread th; Dispatcher d;
            lock (gate) { th = thread; d = dispatcher; thread = null; dispatcher = null; }
            if (d != null) { try { d.BeginInvokeShutdown(DispatcherPriority.Send); } catch { } }   // not InvokeShutdown: it could wait forever
            if (th != null) { try { th.Join(1500); } catch { } }
        }

        // Short text shown when a control has no label: what is printed on the box (nothing for arrows and knobs).
        public static string Printed(Cb1Control c)
        {
            if (c.Shape == "round") return c.Id;
            if (c.Shape == "big") return "ENGINE START";
            return "";
        }
    }

    public class Cb1OverlayWindow : Window
    {
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int index, int value);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
        const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10;
        static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        static readonly Brush RimKnob = Hex("#555B63", 255), RimDark = Hex("#15171A", 255), Clear = Brushes.Transparent, LitGlow = Hex("#00C846", 150), LitText = Hex("#4DFF88", 255);

        class CellRef { public Cb1Control C; public Shape Icon; public Brush Cap, CapGlow; public Border Box; public TextBlock Label; public double LabelOpacity; public Func<GameSnap, int> State; }
        class TitleRef { public TextBlock Text; public Func<GameSnap, int> State; }

        readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        readonly List<CellRef> cells = new List<CellRef>();
        readonly List<TitleRef> titles = new List<TitleRef>();
        readonly ScaleTransform scale = new ScaleTransform(1, 1);
        Border root;
        IntPtr hwnd;
        bool clickThrough, styled;
        int builtRevision = -1;
        string builtProfile;
        bool builtLocked, builtOnly;
        double builtOpacity = -1;
        bool toggled;
        string toggleKey;
        int toggleCount;
        DateTime lastTopmost = DateTime.MinValue, saveAt = DateTime.MaxValue;

        public Cb1OverlayWindow()
        {
            Title = "CB1 Cockpit LEDs overlay";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            Focusable = false;
            SourceInitialized += delegate { hwnd = new WindowInteropHelper(this).Handle; ApplyStyle(clickThrough); };
            MouseLeftButtonDown += OnDown;
            MouseWheel += OnWheel;
            timer.Tick += delegate { try { Tick(); } catch { } };
            timer.Start();
        }

        static SolidColorBrush Frozen(Color c) { SolidColorBrush b = new SolidColorBrush(c); b.Freeze(); return b; }
        static SolidColorBrush Hex(string hex, byte alpha)
        {
            int v = Cb1Engine.ParseHex(hex);
            return Frozen(Color.FromArgb(alpha, (byte)((v >> 16) & 255), (byte)((v >> 8) & 255), (byte)(v & 255)));
        }

        // ---------- window behaviour ----------
        void ApplyStyle(bool through)
        {
            if (hwnd == IntPtr.Zero) return;
            int ex = GetWindowLong(hwnd, GWL_EXSTYLE) | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            ex = through ? ex | WS_EX_TRANSPARENT : ex & ~WS_EX_TRANSPARENT;
            SetWindowLong(hwnd, GWL_EXSTYLE, ex);
            styled = true;
        }

        void OnDown(object sender, MouseButtonEventArgs e)
        {
            Cb1LedsPlugin p = Cb1LedsPlugin.Current;
            if (p == null || p.Settings == null || p.Settings.OverlayLocked) return;
            double x = Left, y = Top;
            try { DragMove(); } catch { }   // returns when the button is released
            if (Left == x && Top == y) return;
            // Only a drag by the user is saved: Windows also moves the window when a monitor goes away
            p.Settings.OverlayX = Left; p.Settings.OverlayY = Top; p.Settings.OverlayPlaced = true;
            saveAt = DateTime.Now.AddSeconds(1);
        }

        void OnWheel(object sender, MouseWheelEventArgs e)
        {
            Cb1LedsPlugin p = Cb1LedsPlugin.Current;
            if (p == null || p.Settings == null || p.Settings.OverlayLocked) return;
            p.Settings.OverlayScale = Math.Round(Math.Max(0.5, Math.Min(2.0, p.Settings.OverlayScale + (e.Delta > 0 ? 0.05 : -0.05))), 2);
            saveAt = DateTime.Now.AddSeconds(1);
        }

        // Saved position, kept on screen (a monitor may have been unplugged); top-left of the work area the first time.
        // The saved position itself is not changed, so the overlay goes back to its monitor when that one returns.
        void Place(Cb1Settings s)
        {
            double vl = SystemParameters.VirtualScreenLeft, vt = SystemParameters.VirtualScreenTop;
            double vw = SystemParameters.VirtualScreenWidth, vh = SystemParameters.VirtualScreenHeight;
            double x = s.OverlayX, y = s.OverlayY;
            if (!s.OverlayPlaced || double.IsNaN(x) || double.IsNaN(y)) { x = SystemParameters.WorkArea.Left + 60; y = SystemParameters.WorkArea.Top + 60; }
            x = Math.Max(vl - 100, Math.Min(vl + vw - 80, x));
            y = Math.Max(vt, Math.Min(vt + vh - 60, y));
            Left = x; Top = y;
            if (!s.OverlayPlaced) { s.OverlayX = x; s.OverlayY = y; s.OverlayPlaced = true; saveAt = DateTime.Now.AddSeconds(1); }
        }

        // Settings are written by SimHub's UI thread, like every other save of this plugin.
        static void SaveOnSimHubThread(Cb1LedsPlugin p)
        {
            try
            {
                Application app = Application.Current;
                if (app != null) app.Dispatcher.BeginInvoke(new Action(() => { try { p.Save(); } catch { } }));
                else p.Save();
            }
            catch { }
        }

        // ---------- every 50 ms ----------
        void Tick()
        {
            Cb1LedsPlugin p = Cb1LedsPlugin.Current;
            if (p == null || p.Engine == null || p.Settings == null || !p.Settings.OverlayOn)
            {
                if (IsVisible) Hide();
                return;
            }
            Cb1Settings s = p.Settings;
            Cb1Engine e = p.Engine;

            if (DateTime.Now >= saveAt) { saveAt = DateTime.MaxValue; SaveOnSimHubThread(p); }

            string profile = e.LabelProfile(e.GameName);
            if (builtRevision != Cb1Overlay.Revision || builtProfile != profile || builtLocked != s.OverlayLocked || builtOnly != s.OverlayOnlyLabelled)
            {
                builtRevision = Cb1Overlay.Revision; builtProfile = profile; builtLocked = s.OverlayLocked; builtOnly = s.OverlayOnlyLabelled;
                Content = Build(e, s, profile);
                builtOpacity = -1;
            }
            if (Math.Abs(builtOpacity - s.OverlayOpacity) > 0.001)
            {
                builtOpacity = s.OverlayOpacity;
                root.Background = Frozen(Color.FromArgb((byte)Math.Round(255 * builtOpacity), 0x18, 0x1A, 0x1E));
            }
            scale.ScaleX = scale.ScaleY = s.OverlayScale;
            if (!styled || clickThrough != s.OverlayLocked) { clickThrough = s.OverlayLocked; ApplyStyle(clickThrough); }
            if (!s.OverlayPlaced && IsVisible) Place(s);   // "Re-centre" on the plugin page

            bool show = ShouldShow(e, s);
            if (show && !IsVisible) { Place(s); Show(); lastTopmost = DateTime.MinValue; }
            else if (!show && IsVisible) Hide();
            if (!IsVisible) return;

            // Some borderless games put themselves on top again: claim the top spot back every 2 s, without the focus
            if ((DateTime.Now - lastTopmost).TotalSeconds > 2 && hwnd != IntPtr.Zero)
            {
                lastTopmost = DateTime.Now;
                SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }

            // Ignition on, engine off: ENGINE START pulses
            bool hint = e.EngineHint;
            double beat = (1 - Math.Cos(Math.PI * e.Now)) / 2;   // 0..1..0 in 2 s
            // Green: the function named by the label is active in the game (blinking: available)
            GameSnap car = s.OverlayCarState ? e.CarState() : null;
            bool blink = e.Now % 0.6 < 0.3;
            foreach (TitleRef r in titles)
            {
                bool on = Lit(r.State, car, blink);
                r.Text.Foreground = on ? LitText : Brushes.White;
                r.Text.Opacity = on ? 1 : 0.7;
            }
            foreach (CellRef c in cells)
            {
                bool white = false, red = false;
                switch (c.C.Kind)
                {
                    case CtlKind.Pulse: white = e.SeenRecently(c.C.Id, 0.35); break;
                    case CtlKind.Button:
                    case CtlKind.Hat: white = e.IsOn(c.C) || e.SeenRecently(c.C.Id, 0.15); break;
                    default: red = e.IsOn(c.C); break;
                }
                c.Icon.Fill = white ? Brushes.White : c.Cap;
                c.Icon.Stroke = red ? Brushes.Red : (c.C.Shape == "knob" ? RimKnob : RimDark);
                c.Icon.StrokeThickness = red ? 3 : 1.5;
                bool pulse = hint && !white && c.C.Id == "ENGINE";
                c.Icon.Opacity = pulse ? 0.25 + 0.75 * beat : 1;
                bool lit = Lit(c.State, car, blink);
                c.Label.Opacity = lit ? 1 : c.LabelOpacity;   // a printed name is dim: unreadable on green
                c.Box.Background = white ? c.CapGlow : lit ? LitGlow : red || (pulse && beat > 0.5) ? c.CapGlow : Clear;
            }
        }

        static bool Lit(Func<GameSnap, int> state, GameSnap car, bool blink)
        {
            if (state == null || car == null) return false;
            int v = state(car);
            return v == Cb1CarState.Active || (v == Cb1CarState.Available && blink);
        }

        bool ShouldShow(Cb1Engine e, Cb1Settings s)
        {
            string key = s.OverlayKey ?? "";
            int count = e.PressCount(key);
            if (toggleKey != key) { toggleKey = key; toggleCount = count; toggled = false; }
            if (count != toggleCount) { toggleCount = count; toggled = !toggled; }

            if (!s.OverlayLocked) return Cb1Overlay.PageOpen;   // placement: visible while the plugin page is open
            if (s.OverlayGameOnly)
            {
                GameSnap g = e.CurrentGame();
                if (g == null || !g.Launched) return false;
            }
            switch (s.OverlayMode)
            {
                case "Press": return e.Now - e.LastPressAt < s.OverlaySeconds;
                case "Hold":
                    {
                        Cb1Control c = Cb1Layout.Find(key);
                        return c != null && (e.IsOn(c) || e.SeenRecently(key, 0.15));
                    }
                case "Toggle":
                    {
                        Cb1Control c = Cb1Layout.Find(key);
                        if (c != null && (c.Kind == CtlKind.Latch || c.Kind == CtlKind.Position) && !Cb1Layout.IsSpring(c)) return e.IsOn(c);
                        return toggled;
                    }
                default: return true;
            }
        }

        // ---------- drawing ----------
        UIElement Build(Cb1Engine e, Cb1Settings s, string profile)
        {
            cells.Clear();
            titles.Clear();
            Dictionary<string, string> labels = e.GetLabels(profile);
            bool only = s.OverlayOnlyLabelled;

            StackPanel main = new StackPanel();
            DockPanel head = new DockPanel { Margin = new Thickness(4, 0, 4, 4) };
            head.Children.Add(new TextBlock { Text = "CB1  ·  " + (profile == Cb1Engine.AllGames ? Loc.T("ov.default") : profile), Foreground = Brushes.White, Opacity = 0.55, FontSize = 11 });
            main.Children.Add(head);
            if (!s.OverlayLocked)
                main.Children.Add(new TextBlock { Text = Loc.T("ov.hint"), Foreground = Hex("#FFC800", 255), FontSize = 11, Margin = new Thickness(4, 0, 4, 6), TextWrapping = TextWrapping.Wrap, MaxWidth = 520 });

            // Top: ABS and TC knobs, the covered switch and ENGINE START
            StackPanel top = Row();
            top.Children.Add(Group(BlockTitle(labels, "G_ABS", "ABS"), Stack(Cell("ABS_LEFT", labels, only, false), Cell("ABS_PUSH", labels, only, false), Cell("ABS_RIGHT", labels, only, false))));
            top.Children.Add(Group(BlockTitle(labels, "G_TC", "TC"), Stack(Cell("TC_LEFT", labels, only, false), Cell("TC_PUSH", labels, only, false), Cell("TC_RIGHT", labels, only, false))));
            top.Children.Add(Group(null, Stack(Cell("KILL", labels, only, false), Cell("ENGINE", labels, only, false))));
            main.Children.Add(top);

            // Middle: the 8 buttons (2 x 4) and ESC / ENTER / joystick
            StackPanel mid = Row();
            Grid buttons = new Grid();
            for (int i = 0; i < 2; i++) buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            for (int i = 0; i < 4; i++) buttons.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            string[] names = { "HANDLE", "CRUISE", "FLASH", "AUDIO", "WIPERS", "MAP", "LIGHT", "TALK" };
            for (int i = 0; i < 8; i++)
            {
                Border b = Cell(names[i], labels, only, false);
                b.MinWidth = 120;
                Grid.SetColumn(b, i % 2); Grid.SetRow(b, i / 2);
                buttons.Children.Add(b);
            }
            mid.Children.Add(Group(null, buttons));

            StackPanel rightBlock = new StackPanel();
            StackPanel escEnter = Row();
            escEnter.Children.Add(Cell("ESC", labels, only, false));
            escEnter.Children.Add(Cell("ENTER", labels, only, false));
            rightBlock.Children.Add(escEnter);
            Grid joy = new Grid { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
            for (int i = 0; i < 3; i++) { joy.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); joy.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); }
            AddAt(joy, Cell("JOY_UP", labels, only, false, true), 1, 0);
            AddAt(joy, Cell("JOY_LEFT", labels, only, true), 0, 1);
            AddAt(joy, new Ellipse { Width = 26, Height = 26, Fill = Hex("#111315", 255), Stroke = Hex("#555B63", 255), StrokeThickness = 2, Margin = new Thickness(4), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, 1, 1);
            AddAt(joy, Cell("JOY_RIGHT", labels, only, false), 2, 1);
            AddAt(joy, Cell("JOY_DOWN", labels, only, false, true), 1, 2);
            rightBlock.Children.Add(joy);
            mid.Children.Add(Group(null, rightBlock));
            main.Children.Add(mid);

            // Bottom: the four switches, up and down
            StackPanel bottom = Row();
            for (int i = 1; i <= 4; i++)
                bottom.Children.Add(Group(BlockTitle(labels, "G_T" + i, Loc.F("num", i)), Stack(Cell("T" + i + "_UP", labels, only, false), Cell("T" + i + "_DOWN", labels, only, false))));
            main.Children.Add(bottom);

            root = new Border
            {
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(8),
                BorderThickness = new Thickness(s.OverlayLocked ? 1 : 2),
                BorderBrush = s.OverlayLocked ? Hex("#3A3F46", 200) : Hex("#FFC800", 255),
                Child = main,
                LayoutTransform = scale,
                SnapsToDevicePixels = true
            };
            TextOptions.SetTextFormattingMode(root, TextFormattingMode.Display);
            return root;
        }

        static StackPanel Row() { return new StackPanel { Orientation = Orientation.Horizontal }; }

        static StackPanel Stack(params UIElement[] items)
        {
            StackPanel sp = new StackPanel();
            foreach (UIElement u in items) sp.Children.Add(u);
            return sp;
        }

        static void AddAt(Grid g, UIElement u, int col, int row) { Grid.SetColumn(u, col); Grid.SetRow(u, row); g.Children.Add(u); }

        // Title of a block: the user's own (e.g. "ERS" instead of "TC") or the default.
        static string BlockTitle(Dictionary<string, string> labels, string key, string def)
        {
            string v;
            return labels.TryGetValue(key, out v) && !string.IsNullOrWhiteSpace(v) ? v.Trim() : def;
        }

        // A panel like the box's blue-edged blocks; hidden when none of its controls is shown.
        Border Group(string title, UIElement content)
        {
            StackPanel sp = new StackPanel();
            if (title != null)
            {
                TextBlock tb = new TextBlock { Text = title, Foreground = Brushes.White, Opacity = 0.7, FontWeight = FontWeights.Bold, FontSize = 11, Margin = new Thickness(4, 0, 4, 2) };
                sp.Children.Add(tb);
                Func<GameSnap, int> state = Cb1CarState.For(title);
                if (state != null) titles.Add(new TitleRef { Text = tb, State = state });
            }
            sp.Children.Add(content);
            Border b = new Border { Background = Hex("#26292E", 170), BorderBrush = Hex("#2D6CDF", 220), BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(10), Padding = new Thickness(4), Margin = new Thickness(3), Child = sp, VerticalAlignment = VerticalAlignment.Top };
            if (!HasVisibleCell(content)) b.Visibility = Visibility.Collapsed;
            return b;
        }

        static bool HasVisibleCell(DependencyObject d)
        {
            Border b = d as Border;
            if (b != null && b.Tag is string) return b.Visibility == Visibility.Visible;
            foreach (object o in LogicalTreeHelper.GetChildren(d))
            {
                DependencyObject c = o as DependencyObject;
                if (c != null && HasVisibleCell(c)) return true;
            }
            return false;
        }

        // A control's icon and its label. textLeft: label before the icon (left joystick arrow).
        Border Cell(string id, Dictionary<string, string> labels, bool only, bool textLeft, bool vertical = false)
        {
            Cb1Control c = Cb1Layout.Find(id);
            string text;
            bool has = labels.TryGetValue(id, out text) && !string.IsNullOrWhiteSpace(text);
            string shown = has ? text.Trim() : Cb1Overlay.Printed(c);

            Shape icon = MakeIcon(c);
            FrameworkElement iconHost = new Grid { Width = c.Shape == "big" ? 30 : 24, Height = c.Shape == "kill" ? 30 : 24, Children = { icon }, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            TextBlock tb = new TextBlock
            {
                Text = shown, Foreground = Brushes.White, Opacity = has ? 1 : 0.45, FontSize = 13,
                FontWeight = has ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap, MaxWidth = 130,
                VerticalAlignment = VerticalAlignment.Center, TextAlignment = vertical ? TextAlignment.Center : textLeft ? TextAlignment.Right : TextAlignment.Left,
                Margin = vertical ? new Thickness(0, 1, 0, 1) : textLeft ? new Thickness(0, 0, 6, 0) : new Thickness(6, 0, 0, 0)
            };
            if (shown.Length == 0) tb.Visibility = Visibility.Collapsed;

            StackPanel sp = new StackPanel { Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal, HorizontalAlignment = vertical ? HorizontalAlignment.Center : HorizontalAlignment.Left };
            // Joystick up: label above the arrow; down: below
            if (vertical && id.EndsWith("UP")) { sp.Children.Add(tb); sp.Children.Add(iconHost); }
            else if (textLeft) { sp.Children.Add(tb); sp.Children.Add(iconHost); }
            else { sp.Children.Add(iconHost); sp.Children.Add(tb); }

            Border box = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(4, 2, 6, 2), Margin = new Thickness(1), Child = sp, Tag = id, HorizontalAlignment = textLeft ? HorizontalAlignment.Right : HorizontalAlignment.Stretch };
            if (only && !has) box.Visibility = Visibility.Hidden;
            int cap = Cb1Engine.ParseHex(c.Cap);
            cells.Add(new CellRef
            {
                Label = tb, LabelOpacity = tb.Opacity,
                C = c, Icon = icon, Box = box, Cap = icon.Fill, State = Cb1CarState.For(shown),
                CapGlow = Frozen(Color.FromArgb(110, (byte)((cap >> 16) & 255), (byte)((cap >> 8) & 255), (byte)(cap & 255)))
            });
            return box;
        }

        static Shape MakeIcon(Cb1Control c)
        {
            Brush fill = Hex(c.Cap, 255);
            switch (c.Shape)
            {
                case "round": return new Ellipse { Width = 20, Height = 20, Fill = fill, Stroke = Hex("#15171A", 255), StrokeThickness = 1.5 };
                case "big": return new Ellipse { Width = 26, Height = 26, Fill = fill, Stroke = Hex("#15171A", 255), StrokeThickness = 1.5 };
                case "knob": return new Ellipse { Width = 20, Height = 20, Fill = fill, Stroke = Hex("#555B63", 255), StrokeThickness = 2 };
                case "kill": return new Rectangle { Width = 13, Height = 26, RadiusX = 3, RadiusY = 3, Fill = fill, Stroke = Hex("#15171A", 255), StrokeThickness = 1.5 };
                default:
                    {
                        Polygon p = new Polygon { Fill = fill, Stroke = Hex("#15171A", 255), StrokeThickness = 1.5, Stretch = Stretch.None };
                        double x = 12, y = 12, a = 9, b = 6.5;
                        if (c.Shape == "arrowL") p.Points = new PointCollection { new Point(x - a, y), new Point(x + b, y - a), new Point(x + b, y + a) };
                        else if (c.Shape == "arrowR") p.Points = new PointCollection { new Point(x + a, y), new Point(x - b, y - a), new Point(x - b, y + a) };
                        else if (c.Shape == "arrowU") p.Points = new PointCollection { new Point(x, y - a), new Point(x - a, y + b), new Point(x + a, y + b) };
                        else p.Points = new PointCollection { new Point(x, y + a), new Point(x - a, y - b), new Point(x + a, y - b) };
                        return p;
                    }
            }
        }
    }

    // "On-screen overlay" section of the plugin page.
    public class Cb1OverlayPanel : StackPanel
    {
        readonly Func<Cb1LedsPlugin> plugin;
        readonly Action changed;
        readonly TextBlock profileText, lockNote;
        readonly ComboBox mode, key;
        readonly StackPanel keyRow, secsRow, body;
        readonly CheckBox lockBox;
        readonly Slider size;

        Cb1Settings S { get { return plugin().Settings; } }
        Cb1Engine E { get { return plugin().Engine; } }

        void Changed() { changed(); Cb1Overlay.Touch(); }

        public Cb1OverlayPanel(Func<Cb1LedsPlugin> plugin, Action changed)
        {
            this.plugin = plugin;
            this.changed = changed;

            CheckBox on = new CheckBox { Content = Loc.T("ov.on"), IsChecked = S.OverlayOn, Margin = new Thickness(0, 0, 0, 2) };
            Children.Add(Cb1Look.Card(Loc.T("ov.header"), null, on, Cb1Look.Note(Loc.T("ov.note"))));
            body = new StackPanel();
            Children.Add(body);
            on.Checked += delegate { S.OverlayOn = true; Changed(); body.IsEnabled = true; };
            on.Unchecked += delegate { S.OverlayOn = false; Changed(); body.IsEnabled = false; };
            body.IsEnabled = S.OverlayOn;

            StackPanel labelsRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            Button edit = Cb1Look.Button(Loc.T("ov.edit"));
            edit.Click += delegate { Cb1LabelsEditor.Open(plugin(), Window.GetWindow(this), changed); };
            labelsRow.Children.Add(edit);
            profileText = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0), Opacity = 0.8, TextWrapping = TextWrapping.Wrap, MaxWidth = 300 };
            labelsRow.Children.Add(profileText);

            mode = new ComboBox { Width = 300, HorizontalAlignment = HorizontalAlignment.Left };
            foreach (string m in Cb1Overlay.Modes) mode.Items.Add(new ComboBoxItem { Content = Loc.T("ov.m." + m), Tag = m });
            mode.SelectedItem = mode.Items.Cast<ComboBoxItem>().FirstOrDefault(x => (string)x.Tag == S.OverlayMode) ?? mode.Items[0];
            mode.SelectionChanged += delegate
            {
                ComboBoxItem it = mode.SelectedItem as ComboBoxItem;
                if (it != null) { S.OverlayMode = (string)it.Tag; Changed(); Refresh(); }
            };

            keyRow = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
            StackPanel kr = new StackPanel { Orientation = Orientation.Horizontal };
            kr.Children.Add(new TextBlock { Text = Loc.T("ov.key"), VerticalAlignment = VerticalAlignment.Center });
            key = new ComboBox { Width = 250 };
            foreach (Cb1Control c in Cb1Layout.Controls) if (c.Kind != CtlKind.Pulse) key.Items.Add(new ComboBoxItem { Content = Loc.Control(c), Tag = c.Id });
            key.SelectedItem = key.Items.Cast<ComboBoxItem>().FirstOrDefault(x => (string)x.Tag == S.OverlayKey) ?? key.Items[0];
            key.SelectionChanged += delegate
            {
                ComboBoxItem it = key.SelectedItem as ComboBoxItem;
                if (it != null) { S.OverlayKey = (string)it.Tag; Changed(); }
            };
            kr.Children.Add(key);
            kr.Children.Add(Cb1Look.Help(Loc.T("ov.keyNote")));
            keyRow.Children.Add(kr);

            secsRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            TextBlock secsText = new TextBlock { Width = 110, VerticalAlignment = VerticalAlignment.Center, Text = Loc.F("ov.secs", S.OverlaySeconds) };
            Slider secs = new Slider { Minimum = 1, Maximum = 15, TickFrequency = 1, IsSnapToTickEnabled = true, Width = 180, Value = S.OverlaySeconds };
            secs.ValueChanged += delegate { S.OverlaySeconds = (int)secs.Value; secsText.Text = Loc.F("ov.secs", S.OverlaySeconds); changed(); };
            secsRow.Children.Add(secsText);
            secsRow.Children.Add(secs);

            CheckBox gameOnly = new CheckBox { Content = Loc.T("ov.gameOnly"), IsChecked = S.OverlayGameOnly, Margin = new Thickness(0, 8, 0, 0) };
            gameOnly.Checked += delegate { S.OverlayGameOnly = true; Changed(); };
            gameOnly.Unchecked += delegate { S.OverlayGameOnly = false; Changed(); };
            body.Children.Add(Cb1Look.Card(Loc.T("ov.show"), null, mode, keyRow, secsRow, gameOnly));

            CheckBox onlyLabelled = new CheckBox { Content = Loc.T("ov.onlyLabelled"), IsChecked = S.OverlayOnlyLabelled, Margin = new Thickness(0, 4, 0, 0) };
            onlyLabelled.Checked += delegate { S.OverlayOnlyLabelled = true; Changed(); };
            onlyLabelled.Unchecked += delegate { S.OverlayOnlyLabelled = false; Changed(); };
            CheckBox carState = new CheckBox { Content = Loc.T("ov.car"), IsChecked = S.OverlayCarState, Margin = new Thickness(0, 4, 0, 0) };
            carState.Checked += delegate { S.OverlayCarState = true; changed(); };
            carState.Unchecked += delegate { S.OverlayCarState = false; changed(); };
            body.Children.Add(Cb1Look.Card(Loc.T("ov.labels"), null, labelsRow, onlyLabelled, Cb1Look.WithHelp(carState, Loc.T("ov.carNote"))));

            StackPanel sizeRow = SliderRow(Loc.T("ov.size"), 50, 200, S.OverlayScale * 100, v => { S.OverlayScale = v / 100.0; changed(); });
            size = (Slider)sizeRow.Children[1];
            StackPanel opacityRow = SliderRow(Loc.T("ov.opacity"), 0, 100, S.OverlayOpacity * 100, v => { S.OverlayOpacity = v / 100.0; changed(); });

            StackPanel lockRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            lockBox = new CheckBox { Content = Loc.T("ov.lock"), IsChecked = S.OverlayLocked, VerticalAlignment = VerticalAlignment.Center };
            lockBox.Checked += delegate { S.OverlayLocked = true; Changed(); Refresh(); };
            lockBox.Unchecked += delegate { S.OverlayLocked = false; Changed(); Refresh(); };
            lockRow.Children.Add(lockBox);
            Button reset = Cb1Look.Button(Loc.T("ov.reset"));
            reset.Margin = new Thickness(14, 0, 0, 0);
            reset.Click += delegate { S.OverlayPlaced = false; changed(); };
            lockRow.Children.Add(reset);
            lockNote = Cb1Look.Note(Loc.T("ov.lockNote"));
            body.Children.Add(Cb1Look.Card(Loc.T("ov.look"), null, sizeRow, opacityRow, lockRow, lockNote));
            Refresh();
        }

        static StackPanel SliderRow(string label, double min, double max, double value, Action<double> set)
        {
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            TextBlock t = new TextBlock { Width = 150, VerticalAlignment = VerticalAlignment.Center };
            Slider sl = new Slider { Minimum = min, Maximum = max, Width = 260, Value = Math.Max(min, Math.Min(max, value)), TickFrequency = 5, IsSnapToTickEnabled = true };
            Action upd = () => { t.Text = label + "  " + (int)Math.Round(sl.Value) + " %"; };
            sl.ValueChanged += delegate { upd(); set(sl.Value); };
            upd();
            row.Children.Add(t);
            row.Children.Add(sl);
            return row;
        }

        public void Refresh()
        {
            Cb1LedsPlugin p = plugin();
            if (p == null || p.Engine == null) return;
            string game = E.GameName;
            string prof = E.LabelProfile(game);
            profileText.Text = Loc.F("ov.profileNow", prof == Cb1Engine.AllGames ? Loc.T("ov.default") : prof)
                + (string.IsNullOrEmpty(game) ? "" : "\n" + Loc.F("ov.gameNow", game));
            keyRow.Visibility = S.OverlayMode == "Hold" || S.OverlayMode == "Toggle" ? Visibility.Visible : Visibility.Collapsed;
            secsRow.Visibility = S.OverlayMode == "Press" ? Visibility.Visible : Visibility.Collapsed;
            lockNote.Visibility = S.OverlayLocked ? Visibility.Collapsed : Visibility.Visible;
            if (lockBox.IsChecked != S.OverlayLocked) lockBox.IsChecked = S.OverlayLocked;
            // The mouse wheel on the overlay changes the size too
            if (Math.Abs(size.Value - S.OverlayScale * 100) > 0.5) size.Value = Math.Round(S.OverlayScale * 100);
        }
    }

    // Window to type the labels, one profile at a time. Pressing a control on the CB1 selects its box.
    public static class Cb1LabelsEditor
    {
        static readonly string[][] Sections = {
            new[] { "le.top", "ABS_LEFT", "ABS_PUSH", "ABS_RIGHT", "TC_LEFT", "TC_PUSH", "TC_RIGHT", "KILL", "ENGINE" },
            new[] { "le.buttons", "HANDLE", "CRUISE", "FLASH", "AUDIO", "WIPERS", "MAP", "LIGHT", "TALK", "ESC", "ENTER" },
            new[] { "le.joy", "JOY_UP", "JOY_DOWN", "JOY_LEFT", "JOY_RIGHT" },
            new[] { "le.bottom", "T1_UP", "T1_DOWN", "T2_UP", "T2_DOWN", "T3_UP", "T3_DOWN", "T4_UP", "T4_DOWN" },
            new[] { "le.titles", "G_ABS", "G_TC", "G_T1", "G_T2", "G_T3", "G_T4" } };

        static SolidColorBrush Rgb(string hex)
        {
            int v = Cb1Engine.ParseHex(hex);
            SolidColorBrush b = new SolidColorBrush(Color.FromRgb((byte)((v >> 16) & 255), (byte)((v >> 8) & 255), (byte)(v & 255)));
            b.Freeze();
            return b;
        }

        static bool Same(Dictionary<string, string> a, Dictionary<string, string> b)
        {
            if (a.Count != b.Count) return false;
            foreach (KeyValuePair<string, string> kv in a) { string v; if (!b.TryGetValue(kv.Key, out v) || v != kv.Value) return false; }
            return true;
        }

        public static void Open(Cb1LedsPlugin p, Window owner, Action changed)
        {
            if (p == null || p.Engine == null) return;
            Cb1Engine e = p.Engine;

            // Working copy of every profile; written back only on Save
            Dictionary<string, Dictionary<string, string>> work = new Dictionary<string, Dictionary<string, string>>();
            work[Cb1Engine.AllGames] = e.GetLabels(Cb1Engine.AllGames);
            foreach (string k in e.LabelProfiles()) work[k] = e.GetLabels(k);
            HashSet<string> deleted = new HashSet<string>();
            HashSet<string> existed = new HashSet<string>(work.Keys);
            string game = e.GameName;

            Window w = new Window { Title = Loc.T("le.title"), SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false };
            if (owner != null) w.Owner = owner;
            // Own colours: SimHub's theme gives text boxes the window's colour, which made the labels unreadable
            w.Background = Rgb("#202327");
            w.Foreground = Brushes.White;
            StackPanel sp = new StackPanel { Margin = new Thickness(16) };

            StackPanel top = new StackPanel { Orientation = Orientation.Horizontal };
            top.Children.Add(new TextBlock { Text = Loc.T("le.profile"), VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Bold });
            ComboBox profiles = new ComboBox { Width = 280 };
            top.Children.Add(profiles);
            Button del = new Button { Content = Loc.T("le.delete"), Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(10, 0, 0, 0) };
            top.Children.Add(del);
            sp.Children.Add(top);
            sp.Children.Add(new TextBlock { Text = Loc.T("le.help"), TextWrapping = TextWrapping.Wrap, MaxWidth = 760, Opacity = 0.75, Margin = new Thickness(0, 8, 0, 2) });
            TextBlock gameHelp = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 760, Opacity = 0.75, Margin = new Thickness(0, 0, 0, 8) };
            sp.Children.Add(gameHelp);

            Dictionary<string, TextBox> boxes = new Dictionary<string, TextBox>();
            Grid cols = new Grid();
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel c0 = new StackPanel { Margin = new Thickness(0, 0, 24, 0) }, c1 = new StackPanel();
            Grid.SetColumn(c1, 1);
            cols.Children.Add(c0); cols.Children.Add(c1);
            for (int si = 0; si < Sections.Length; si++)
            {
                StackPanel col = si < 2 ? c0 : c1;
                if (si == 1) col = c1;   // top + joystick + switches on one side would be too tall: buttons go right
                if (si == 2 || si == 4) col = c0;
                col.Children.Add(new TextBlock { Text = Loc.T(Sections[si][0]).ToUpperInvariant(), FontWeight = FontWeights.Bold, Margin = new Thickness(0, 8, 0, 4), Opacity = 0.9 });
                for (int i = 1; i < Sections[si].Length; i++)
                {
                    string id = Sections[si][i];
                    Cb1Control c = Cb1Layout.Find(id);
                    // Block titles: "G_ABS", "G_TC", "G_T1".."G_T4"
                    string label = c != null ? Loc.Control(c) : id.StartsWith("G_T") && id.Length == 4 && char.IsDigit(id[3]) ? Loc.F("le.G_T", id.Substring(3)) : Loc.T("le." + id);
                    DockPanel row = new DockPanel { Margin = new Thickness(0, 1, 0, 1) };
                    TextBlock name = new TextBlock { Text = label, Width = 210, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = label };
                    TextBox tb = new TextBox
                    {
                        Width = 170, MaxLength = 28, Padding = new Thickness(3, 2, 3, 2),
                        Background = Rgb("#FFFFFF"), Foreground = Brushes.Black, CaretBrush = Brushes.Black,
                        BorderBrush = Rgb("#8A9099"), BorderThickness = new Thickness(1)
                    };
                    row.Children.Add(name);
                    row.Children.Add(tb);
                    col.Children.Add(row);
                    boxes[id] = tb;
                }
            }
            sp.Children.Add(cols);

            string current = null;
            bool loading = false;
            Action store = () =>
            {
                if (current == null) return;
                Dictionary<string, string> d = new Dictionary<string, string>();
                foreach (KeyValuePair<string, TextBox> kv in boxes)
                    if (!string.IsNullOrWhiteSpace(kv.Value.Text)) d[kv.Key] = kv.Value.Text.Trim();
                // Game profile only looked at, nothing changed: no separate copy of "all games" for this game
                bool isNew = !existed.Contains(current) || deleted.Contains(current);
                if (current != Cb1Engine.AllGames && isNew && Same(d, work[Cb1Engine.AllGames])) work.Remove(current);
                else work[current] = d;
            };
            Action<string> load = k =>
            {
                loading = true;
                Dictionary<string, string> d;
                // A new game profile starts as a copy of "all games"
                if (!work.TryGetValue(k, out d)) d = new Dictionary<string, string>(work[Cb1Engine.AllGames]);
                foreach (KeyValuePair<string, TextBox> kv in boxes) { string v; kv.Value.Text = d.TryGetValue(kv.Key, out v) ? v : ""; }
                current = k;
                del.IsEnabled = k != Cb1Engine.AllGames;
                loading = false;
            };
            Action fill = () =>
            {
                gameHelp.Text = string.IsNullOrEmpty(game) ? Loc.T("le.noGame") : Loc.F(work.ContainsKey(game) ? "le.gameOwn" : "le.gameHelp", game);
                profiles.Items.Clear();
                profiles.Items.Add(new ComboBoxItem { Content = Loc.T("ov.default"), Tag = Cb1Engine.AllGames });
                foreach (string k in work.Keys.Where(k => k != Cb1Engine.AllGames).OrderBy(k => k)) profiles.Items.Add(new ComboBoxItem { Content = k, Tag = k });
                if (!string.IsNullOrEmpty(game) && !work.ContainsKey(game)) profiles.Items.Add(new ComboBoxItem { Content = Loc.F("le.new", game), Tag = game });
            };
            fill();
            profiles.SelectionChanged += delegate
            {
                ComboBoxItem it = profiles.SelectedItem as ComboBoxItem;
                if (it == null || loading) return;
                store();
                load((string)it.Tag);
            };
            // Open on the profile of the game in use (or the one being created for it)
            string start = !string.IsNullOrEmpty(game) && work.ContainsKey(game) ? game : Cb1Engine.AllGames;
            profiles.SelectedItem = profiles.Items.Cast<ComboBoxItem>().First(x => (string)x.Tag == start);
            if (current == null) load(start);

            del.Click += delegate
            {
                if (current == null || current == Cb1Engine.AllGames) return;
                string gone = current;
                work.Remove(gone); deleted.Add(gone);
                current = null;
                fill();
                profiles.SelectedIndex = 0;
            };

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
            Button save = new Button { Content = Loc.T("ed.save"), Padding = new Thickness(14, 4, 14, 4), IsDefault = true };
            Button cancel = new Button { Content = Loc.T("ed.cancel"), Padding = new Thickness(14, 4, 14, 4), Margin = new Thickness(8, 0, 0, 0), IsCancel = true };
            save.Click += delegate
            {
                store();
                foreach (string k in deleted) e.RemoveLabels(k);
                foreach (KeyValuePair<string, Dictionary<string, string>> kv in work) e.SetLabels(kv.Key, kv.Value);
                changed();
                p.Save();
                Cb1Overlay.Touch();
                w.Close();
            };
            btns.Children.Add(save);
            btns.Children.Add(cancel);
            sp.Children.Add(btns);
            w.Content = sp;

            // Press a control on the CB1: its box gets the focus
            double seen = e.LastPressAt;
            DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
            t.Tick += delegate
            {
                double at = e.LastPressAt;
                if (at == seen) return;
                seen = at;
                TextBox tb;
                if (boxes.TryGetValue(e.LastControl ?? "", out tb)) { tb.Focus(); tb.SelectAll(); }
            };
            w.Loaded += delegate { t.Start(); };
            w.Closed += delegate { t.Stop(); };
            w.ShowDialog();
        }
    }
}
