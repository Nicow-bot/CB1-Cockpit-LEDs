// Moteur du plugin : lit les commandes, applique les réactions, la couche « jeu » et l'effet de base,
// puis envoie la couleur au CB1. Tourne dans son propre fil, indépendamment de SimHub et de l'interface.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace PxnCb1
{
    // Button : actif tant qu'appuyé.  Latch : bouton à accrochage, actif tant qu'enclenché.
    // Position : position d'interrupteur, active tant qu'il y est.  Pulse : cran de molette (impulsion).
    // Hat : direction du joystick.  Flip : interrupteur qui envoie la même impulsion dans les deux sens.
    public enum CtlKind { Button, Latch, Position, Pulse, Hat, Flip }

    // Une commande physique du CB1 et sa place dans le dessin (coordonnées du dessin : 340 x 452).
    public class Cb1Control
    {
        public string Id, Shape;   // Shape : round, big, knob, kill, arrowL, arrowR, arrowU, arrowD
        public CtlKind Kind;
        public int Byte, Bit, Hat;
        public double X, Y, Size;
        public string Cap;         // couleur du capuchon dans le dessin
        public Cb1Control(string id, CtlKind kind, int b, int bit, string shape, double x, double y, double size, string cap)
        { Id = id; Kind = kind; Byte = b; Bit = bit; Shape = shape; X = x; Y = y; Size = size; Cap = cap; }
        public bool IsActive(byte[] r)
        {
            if (Kind == CtlKind.Hat) return r[5] == Hat;
            return (r[Byte] & (1 << Bit)) != 0;
        }
    }

    public static class Cb1Layout
    {
        public static readonly List<Cb1Control> Controls = Build();
        static readonly Dictionary<string, Cb1Control> ById = Controls.ToDictionary(c => c.Id);

        static Cb1Control HatCtl(string id, int value, string shape, double x, double y)
        {
            Cb1Control c = new Cb1Control(id, CtlKind.Hat, 5, 0, shape, x, y, 15, "#5AA0FF");
            c.Hat = value; return c;
        }

        // Correspondance relevée avec l'assistant de calibrage.
        static List<Cb1Control> Build()
        {
            const string red = "#E8343B", orange = "#F5A623", blue = "#3D7BF0", grey = "#C8CDD3", knob = "#111315", arrow = "#5AA0FF";
            List<Cb1Control> l = new List<Cb1Control>();
            // Molettes : appui (octet 4) et crans (octet 3)
            l.Add(new Cb1Control("ABS_PUSH", CtlKind.Button, 4, 0, "knob", 52, 50, 18, knob));
            l.Add(new Cb1Control("TC_PUSH", CtlKind.Button, 4, 1, "knob", 138, 50, 18, knob));
            l.Add(new Cb1Control("ABS_LEFT", CtlKind.Pulse, 3, 4, "arrowL", 24, 50, 11, arrow));
            l.Add(new Cb1Control("ABS_RIGHT", CtlKind.Pulse, 3, 5, "arrowR", 80, 50, 11, arrow));
            l.Add(new Cb1Control("TC_LEFT", CtlKind.Pulse, 3, 6, "arrowL", 110, 50, 11, arrow));
            l.Add(new Cb1Control("TC_RIGHT", CtlKind.Pulse, 3, 7, "arrowR", 166, 50, 11, arrow));
            // Haut
            l.Add(new Cb1Control("KILL", CtlKind.Flip, 2, 3, "kill", 198, 50, 30, red));
            l.Add(new Cb1Control("ENGINE", CtlKind.Button, 2, 2, "big", 278, 52, 34, red));
            // Bloc de gauche : 2 colonnes x 4 rangées
            string[] names = { "HANDLE", "CRUISE", "FLASH", "AUDIO", "WIPERS", "MAP", "LIGHT", "TALK" };
            string[] caps = { red, red, orange, orange, orange, orange, blue, blue };
            for (int i = 0; i < 8; i++)
                l.Add(new Cb1Control(names[i], i >= 6 ? CtlKind.Latch : CtlKind.Button, 1, i, "round", i % 2 == 0 ? 62 : 126, 140 + (i / 2) * 58, 21, caps[i]));
            // Bloc de droite : ESC, ENTER et joystick
            l.Add(new Cb1Control("ESC", CtlKind.Button, 2, 0, "round", 222, 246, 12, red));
            l.Add(new Cb1Control("ENTER", CtlKind.Button, 2, 1, "round", 290, 246, 12, red));
            l.Add(HatCtl("JOY_UP", 1, "arrowU", 256, 280));
            l.Add(HatCtl("JOY_RIGHT", 3, "arrowR", 294, 318));
            l.Add(HatCtl("JOY_DOWN", 5, "arrowD", 256, 356));
            l.Add(HatCtl("JOY_LEFT", 7, "arrowL", 218, 318));
            // Interrupteurs du bas
            for (int i = 0; i < 4; i++)
            {
                int b = i < 2 ? 2 : 3, bit = i < 2 ? 4 + i * 2 : (i - 2) * 2;
                double x = 44 + i * 78 + 26;
                l.Add(new Cb1Control("T" + (i + 1) + "_UP", CtlKind.Position, b, bit, "arrowU", x, 402, 11, grey));
                l.Add(new Cb1Control("T" + (i + 1) + "_DOWN", CtlKind.Position, b, bit + 1, "arrowD", x, 426, 11, grey));
            }
            return l;
        }

        // Interrupteur n°1 : il revient tout seul au centre, donc il ne reste jamais « en position ».
        public static bool IsSpring(Cb1Control c) { return c.Kind == CtlKind.Position && c.Id.StartsWith("T1_"); }

        public static Cb1Control Find(string id) { Cb1Control c; return id != null && ById.TryGetValue(id, out c) ? c : null; }

        // Anciens identifiants de l'outil PowerShell (« o1.b4 », « sel.3 ») vers les nouveaux.
        public static string FromLegacyId(string old)
        {
            if (string.IsNullOrEmpty(old)) return null;
            if (old.StartsWith("sel."))
            {
                int v; if (!int.TryParse(old.Substring(4), out v)) return null;
                Cb1Control h = Controls.FirstOrDefault(c => c.Kind == CtlKind.Hat && c.Hat == v);
                return h == null ? null : h.Id;
            }
            if (old.Length == 5 && old[0] == 'o' && old[2] == '.' && old[3] == 'b')
            {
                int b = old[1] - '0', bit = old[4] - '0';
                Cb1Control c = Controls.FirstOrDefault(x => x.Kind != CtlKind.Hat && x.Byte == b && x.Bit == bit);
                return c == null ? null : c.Id;
            }
            return null;
        }
    }

    public class Cb1Rule
    {
        public string Id;
        public string Color = "FF0000";
        public string Action = "Flash";
    }

    // Réglages enregistrés par SimHub (JSON).
    public class Cb1Settings
    {
        public int R = 0, G = 255, B = 255, Bright = 8;
        public string Effect = "Fixe";
        public int Speed = 5;
        public bool Reactive = true, GameOn = true;
        public bool GStart = true, GPit = true, GFlags = true, GBlink = true, GAbsTc = true, GFuel = true, GPark = true;
        public bool GEngine, GSpot, GDrs, GShift;   // off by default: ignition on with the engine off, car alongside, DRS available, shift light
        public int ShiftPercent = 98;               // shift light: % of the redline set in SimHub for this car
        public Dictionary<string, string> Colors = new Dictionary<string, string>();   // couleurs du jeu choisies
        public List<Cb1Rule> Rules = new List<Cb1Rule>();
        public string Lang = "auto";
        public bool KillUp;
        public bool Imported;
        public string LedSource = Cb1Engine.SrcPlugin;   // where the colour comes from: see Cb1Engine.Sources

        // On-screen overlay (see Cb1Overlay.cs). Labels: profile ("*" = all games, else SimHub's game name) -> control id -> text.
        public bool OverlayOn, OverlayLocked, OverlayPlaced, OverlayOnlyLabelled;
        public bool OverlayGameOnly = true;
        public bool OverlayCarState = true;   // light up the labels whose function is active in the game (see Cb1CarState.cs)
        public string OverlayMode = "Always", OverlayKey = "TALK";
        public int OverlaySeconds = 4;
        public double OverlayX, OverlayY, OverlayScale = 1.0, OverlayOpacity = 0.8;
        public Dictionary<string, Dictionary<string, string>> Labels = new Dictionary<string, Dictionary<string, string>>();
    }

    // Instantané des données de jeu utiles, rempli par le plugin depuis DataUpdate.
    public class GameSnap
    {
        public bool Running;    // driving: game running, not paused, not in a menu
        public bool Launched;   // game running at all (menus and pause included)
        public string Game = "";
        public double StartSet, StartGo, PitLim, Checkered, Yellow, Blue, Left, Right, Hazard, Abs, Tc, FuelAlert, FuelPct, Park;
        public double EngineOff;   // 1 = ignition on, engine not running
        public double FlagRed, FlagBlack, FlagWhite, FlagGreen, CarNear, DrsReady, DrsOn;
        public double Shift;       // 1 = time to shift up (see Cb1Engine.ShiftNow)
        public double BlackAt, WhiteAt, GreenAt;   // engine time when the flag came out, set by SetGame
        // Only shown on the overlay
        public double Lights, HighBeam, LightFlash, RainLight, Wipers, Cruise, Ignition;
        public long Stamp;      // Stopwatch.GetTimestamp(): not affected by system clock corrections
    }

    public class Cb1Engine
    {
        public static readonly string[] Effects = { "Fixe", "Respiration", "Arc-en-ciel", "Clignotement" };
        public static readonly string[] Actions = { "Flash", "Pulsation", "Maintien", "Clignote tant qu'actif", "Bascule" };

        // LED source. Plugin: this plugin only, the SimHub device is ignored.
        // Device: the PXN CB1 device's effects in SimHub (base effect while SimHub is not driving it).
        // Combined: base effect < SimHub device (while it lights the LED) < game colours < button reactions.
        public const string SrcPlugin = "Plugin", SrcDevice = "Device", SrcCombined = "Combined";
        public static readonly string[] Sources = { SrcPlugin, SrcDevice, SrcCombined };

        // Options de jeu et leurs couleurs réglables, avec les valeurs par défaut.
        public static readonly string[][] GameColorKeys = {
            new[] { "GStart", "StartSet", "StartGo" }, new[] { "GPit", "Pit" }, new[] { "GFlags", "Yellow", "Blue", "Checkered", "FlagRed", "FlagBlack", "FlagWhite", "FlagGreen" },
            new[] { "GShift", "Shift" }, new[] { "GBlink", "Blink" }, new[] { "GSpot", "Spot" }, new[] { "GAbsTc", "Abs", "Tc" }, new[] { "GDrs", "Drs" }, new[] { "GFuel", "Fuel" }, new[] { "GPark", "Park" }, new[] { "GEngine", "Engine" } };
        public static readonly Dictionary<string, string> DefaultColors = new Dictionary<string, string> {
            { "StartSet", "FF0000" }, { "StartGo", "00FF00" }, { "Pit", "A000FF" }, { "Yellow", "FFC800" }, { "Blue", "003CFF" },
            { "Checkered", "FFFFFF" }, { "Blink", "FF5A00" }, { "Abs", "FF7800" }, { "Tc", "00DCFF" }, { "Fuel", "FF0000" }, { "Park", "780000" }, { "Engine", "FF0080" },
            { "FlagRed", "FF0000" }, { "FlagBlack", "FF0000" }, { "FlagWhite", "FFFFFF" }, { "FlagGreen", "00FF00" }, { "Spot", "FF00FF" }, { "Drs", "00FF50" }, { "Shift", "FF0000" } };

        public const int ShiftMin = 80, ShiftMax = 100;

        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint p);
        [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint p);

        const int TickMs = 20;        // fréquence du moteur
        const int FrameEvery = 5;     // effets : une image toutes les 5 itérations = 10 images/s (le CB1 saccade au-delà)
        const int ReactGapMs = 40;    // changements imposés (jeu, boutons) : envoyés presque tout de suite

        public readonly Cb1Settings Settings;
        public readonly object Lock = new object();   // protège Settings.Rules et Settings.Colors
        readonly Cb1Device dev = new Cb1Device();
        readonly Stopwatch clock = Stopwatch.StartNew();
        Thread thread;
        volatile bool running;
        volatile GameSnap game;
        volatile byte[] lastReport;

        // État visible par l'interface
        public volatile string LastControl = "";
        public volatile int ShownColor = -1;           // 0xRRGGBB envoyé en dernier, -1 = rien
        readonly Dictionary<string, double> lastSeen = new Dictionary<string, double>();
        readonly Dictionary<string, bool> flipState = new Dictionary<string, bool>();
        readonly object seenLock = new object();

        // Réactions en cours
        class Overlay { public Cb1Rule Rule; public string Kind; public double Start, End; }
        readonly List<Overlay> transients = new List<Overlay>();
        readonly Dictionary<string, double> holds = new Dictionary<string, double>();
        readonly Dictionary<string, double> toggles = new Dictionary<string, double>();
        readonly object reactLock = new object();
        double lastTry = -10, lastBlinkOn = -10;
        // Démo en cours : écrite par l'interface, lue et terminée par le moteur
        readonly object demoLock = new object();
        double demoStart = -1;
        string demoKey;

        public Cb1Engine(Cb1Settings s)
        {
            Settings = s;
            flipState["KILL"] = s.KillUp;   // position de l'interrupteur à capot gardée d'une session à l'autre
        }

        public bool Connected { get { return dev.Connected; } }
        public double Now { get { return clock.Elapsed.TotalSeconds; } }
        public bool DemoRunning { get { lock (demoLock) return demoStart >= 0; } }

        public void SetGame(GameSnap g)
        {
            GameSnap p = game;
            double t = Now;
            g.BlackAt = CameOut(g.FlagBlack, p == null ? 0 : p.FlagBlack, p == null ? t : p.BlackAt, t);
            g.WhiteAt = CameOut(g.FlagWhite, p == null ? 0 : p.FlagWhite, p == null ? t : p.WhiteAt, t);
            g.GreenAt = CameOut(g.FlagGreen, p == null ? 0 : p.FlagGreen, p == null ? t : p.GreenAt, t);
            // Hidden by a more important flag before its time is up: starts again once it can be seen
            if (g.FlagRed >= 1 || (g.FlagBlack >= 1 && t - g.BlackAt < BlackSecs) || g.Checkered >= 1 || g.Yellow >= 1 || g.Blue >= 1)
            {
                if (t - g.WhiteAt < WhiteSecs) g.WhiteAt = t;
                if (t - g.GreenAt < GreenSecs) g.GreenAt = t;
            }
            if (g.FlagWhite >= 1 && t - g.WhiteAt < WhiteSecs && t - g.GreenAt < GreenSecs) g.GreenAt = t;
            g.Stamp = Stopwatch.GetTimestamp();
            game = g;
        }

        const double BlackSecs = 8, WhiteSecs = 6, GreenSecs = 3;   // how long these flags are shown

        static double CameOut(double now, double before, double since, double t) { return now >= 1 && before >= 1 ? since : t; }

        // Overlay: the game data to light up the labels with (the demo's while one runs), or null.
        public GameSnap CarState()
        {
            double ds; string dk;
            lock (demoLock) { ds = demoStart; dk = demoKey; }
            GameSnap g = ds >= 0 ? DemoSnap(Now - ds, dk) : CurrentGame();
            return g != null && g.Running ? g : null;
        }

        // Overlay: should ENGINE START pulse? (ignition on, engine off; also during the demo of this option)
        public bool EngineHint
        {
            get
            {
                double ds; string dk;
                lock (demoLock) { ds = demoStart; dk = demoKey; }
                if (ds >= 0) { GameSnap d = DemoSnap(Now - ds, dk); return d != null && d.EngineOff >= 1; }
                if (!Settings.GameOn || !Settings.GEngine || Settings.LedSource == SrcDevice) return false;
                GameSnap g = CurrentGame();
                return g != null && g.Running && g.EngineOff >= 1;
            }
        }

        // Last game SimHub reported, even when it is no longer running ("" if none yet).
        public string GameName { get { GameSnap g = game; return g == null || g.Game == null ? "" : g.Game; } }

        // ---------- overlay: presses and labels ----------
        double lastPressAt = -100;
        readonly Dictionary<string, int> pressCount = new Dictionary<string, int>();

        // Time (Now) of the last control used, and how many times a control was pressed / engaged.
        public double LastPressAt { get { lock (seenLock) return lastPressAt; } }
        public int PressCount(string id) { lock (seenLock) { int v; return pressCount.TryGetValue(id, out v) ? v : 0; } }

        void Pressed(string id, double t, bool rising)
        {
            lock (seenLock)
            {
                lastPressAt = t;
                if (rising) { int v; pressCount.TryGetValue(id, out v); pressCount[id] = v + 1; }
            }
        }

        public const string AllGames = "*";

        // Label profile used for a game: its own if it has one, else "all games".
        public string LabelProfile(string game)
        {
            lock (Lock)
                return !string.IsNullOrEmpty(game) && Settings.Labels != null && Settings.Labels.ContainsKey(game) ? game : AllGames;
        }

        public string[] LabelProfiles()
        {
            lock (Lock) return Settings.Labels == null ? new string[0] : Settings.Labels.Keys.Where(k => k != AllGames).OrderBy(k => k).ToArray();
        }

        public Dictionary<string, string> GetLabels(string profile)
        {
            lock (Lock)
            {
                Dictionary<string, string> d;
                if (Settings.Labels != null && Settings.Labels.TryGetValue(profile, out d) && d != null) return new Dictionary<string, string>(d);
                return new Dictionary<string, string>();
            }
        }

        public void SetLabels(string profile, Dictionary<string, string> labels)
        {
            lock (Lock)
            {
                if (Settings.Labels == null) Settings.Labels = new Dictionary<string, Dictionary<string, string>>();
                Settings.Labels[profile] = new Dictionary<string, string>(labels);
            }
        }

        public void RemoveLabels(string profile)
        {
            lock (Lock) if (Settings.Labels != null && profile != AllGames) Settings.Labels.Remove(profile);
        }

        public GameSnap CurrentGame()
        {
            GameSnap g = game;
            if (g == null || (Stopwatch.GetTimestamp() - g.Stamp) / (double)Stopwatch.Frequency > 1.5) return null;
            return g;
        }

        public void Start()
        {
            if (running) return;
            running = true;
            thread = new Thread(Loop);
            thread.IsBackground = true;
            thread.Name = "CB1 LEDs";
            thread.Priority = ThreadPriority.AboveNormal;
            thread.Start();
        }

        public void Stop()
        {
            running = false;
            Thread th = thread;
            thread = null;
            // Le fil du moteur remet la couleur de base et ferme le CB1 lui-même en sortant (voir Loop)
            bool ended = th == null;
            if (th != null) { try { ended = th.Join(1500); } catch { } }
            if (!ended) dev.Close();
        }

        // Démo complète (key = null) ou d'une seule option de jeu (key = "GPit", …).
        public void StartDemo(string key) { lock (demoLock) { demoKey = key; demoStart = Now; } }

        public string GetColor(string key)
        {
            lock (Lock)
            {
                string v;
                if (Settings.Colors != null && Settings.Colors.TryGetValue(key, out v) && !string.IsNullOrEmpty(v)) return v;
            }
            string d; return DefaultColors.TryGetValue(key, out d) ? d : "FFFFFF";
        }

        public void SetColor(string key, int rgb)
        {
            lock (Lock)
            {
                if (Settings.Colors == null) Settings.Colors = new Dictionary<string, string>();
                Settings.Colors[key] = rgb.ToString("X6");
            }
        }

        // Montre la réaction d'une règle pendant 1,5 s (bouton « Tester »).
        public void TestRule(Cb1Rule r)
        {
            double t = Now;
            string kind = r.Action == "Flash" || r.Action == "Pulsation" || r.Action == "Clignote tant qu'actif" ? r.Action : "Test";
            lock (demoLock) demoStart = -1;   // le test se voit même pendant une démo
            double len = kind == "Flash" ? 0.3 : kind == "Pulsation" ? 0.9 : 1.5;
            lock (reactLock) transients.Add(new Overlay { Rule = r, Kind = kind, Start = t, End = t + len });
        }

        // Commande vue active il y a moins de « seconds » (pour l'éclairage du dessin).
        public bool SeenRecently(string id, double seconds)
        {
            lock (seenLock) { double v; return lastSeen.TryGetValue(id, out v) && Now - v < seconds; }
        }

        // État actuel d'une commande : appuyée, enclenchée, en position (ou position suivie pour l'interrupteur à capot).
        public bool IsOn(Cb1Control c)
        {
            if (c.Kind == CtlKind.Flip) { lock (seenLock) { bool v; return flipState.TryGetValue(c.Id, out v) && v; } }
            byte[] r = lastReport;
            return r != null && dev.Connected && c.IsActive(r);
        }

        // Corrige la position suivie d'un interrupteur à impulsion (flèche inversée).
        public void FlipCorrect(string id)
        {
            bool up;
            lock (seenLock) { bool v; flipState.TryGetValue(id, out v); up = !v; flipState[id] = up; }
            if (id == "KILL") Settings.KillUp = up;
        }

        // Commandes dont la réaction « Bascule » est allumée en ce moment.
        public string[] ActiveToggles()
        {
            lock (reactLock) return toggles.Keys.ToArray();
        }

        public void ClearToggles()
        {
            lock (reactLock) toggles.Clear();
        }

        public Cb1Rule GetRule(string id)
        {
            lock (Lock) return Settings.Rules.FirstOrDefault(r => r.Id == id);
        }

        public void SetRule(Cb1Rule rule)
        {
            lock (Lock)
            {
                Settings.Rules.RemoveAll(r => r.Id == rule.Id);
                Settings.Rules.Add(rule);
            }
            lock (reactLock) { holds.Remove(rule.Id); toggles.Remove(rule.Id); }
        }

        public void RemoveRule(string id)
        {
            lock (Lock) Settings.Rules.RemoveAll(r => r.Id == id);
            lock (reactLock) { holds.Remove(id); toggles.Remove(id); }
        }

        void Loop()
        {
            timeBeginPeriod(1);
            try
            {
                double next = clock.Elapsed.TotalMilliseconds, lastSendMs = -1e9;
                long tick = 0;
                while (running)
                {
                    try { Step(tick, ref lastSendMs); } catch { }
                    tick++;
                    next += TickMs;
                    double wait = next - clock.Elapsed.TotalMilliseconds;
                    if (wait < -200) next = clock.Elapsed.TotalMilliseconds;
                    else if (wait > 0) Thread.Sleep((int)Math.Ceiling(wait));
                }
            }
            finally
            {
                // En quittant SimHub : on laisse la couleur de base fixe plutôt qu'un état passager (drapeau, noir d'un clignotement…)
                try
                {
                    Cb1Settings s = Settings;
                    if (dev.Connected) dev.Send((byte)Clamp(s.R), (byte)Clamp(s.G), (byte)Clamp(s.B), (byte)Math.Max(0, Math.Min(8, s.Bright)), true);
                }
                catch { }
                dev.Close();
                timeEndPeriod(1);
            }
        }

        void Step(long tick, ref double lastSendMs)
        {
            double t = Now;
            if (!dev.Connected)
            {
                ShownColor = -1;
                lock (demoLock) demoStart = -1;   // rien à montrer : la page ne doit pas rester sur « Démo en cours »
                if (t - lastTry < 3) return;
                lastTry = t;
                if (!dev.Open()) return;
                lastReport = Baseline(lastReport);
            }

            // 1. Commandes : chaque rapport reçu, dans l'ordre (les crans de molette sont brefs)
            byte[] r;
            while (dev.Reports.TryDequeue(out r)) HandleReport(r, t);
            SyncHolds(t);

            // 2. Effet de base
            Cb1Settings s = Settings;
            int R = s.R, G = s.G, B = s.B, L = s.Bright;
            double period = 0.5 + (10 - s.Speed) * 0.6;
            switch (s.Effect)
            {
                case "Respiration":
                    {
                        double f = 0.03 + 0.97 * (1 - Math.Cos(2 * Math.PI * t / period)) / 2;
                        double k = Math.Pow(f, 2.2);
                        R = (int)Math.Round(R * k); G = (int)Math.Round(G * k); B = (int)Math.Round(B * k);
                        break;
                    }
                case "Arc-en-ciel":
                    {
                        double h = (360 * t / (period * 2)) % 360, x = 1 - Math.Abs((h / 60) % 2 - 1);
                        double[] c;
                        switch ((int)(h / 60))
                        {
                            case 0: c = new double[] { 1, x, 0 }; break;
                            case 1: c = new double[] { x, 1, 0 }; break;
                            case 2: c = new double[] { 0, 1, x }; break;
                            case 3: c = new double[] { 0, x, 1 }; break;
                            case 4: c = new double[] { x, 0, 1 }; break;
                            default: c = new double[] { 1, 0, x }; break;
                        }
                        R = (int)Math.Round(c[0] * 255); G = (int)Math.Round(c[1] * 255); B = (int)Math.Round(c[2] * 255);
                        break;
                    }
                case "Clignotement":
                    if ((t / period) % 1 >= 0.5) L = 0;
                    break;
            }

            // 3. SimHub device (Device / Combined), 4. game layer (or demo), then 5. a button reaction on top
            bool forced = false;
            int lum = s.Bright > 0 ? s.Bright : 8;
            string src = s.LedSource;
            bool deviceOnly = src == SrcDevice;
            int sh;
            // Device: SimHub's colour, black included. Combined: only while SimHub lights the LED.
            // When SimHub is not driving the device (not added, disabled), the base effect stays.
            if (src != SrcPlugin && Cb1SimHubFeed.TryGet(out sh) && (deviceOnly || sh != 0))
            {
                R = (sh >> 16) & 255; G = (sh >> 8) & 255; B = sh & 255; L = lum; forced = true;
            }
            int gc = -1;
            double ds; string dk;
            lock (demoLock) { ds = demoStart; dk = demoKey; }
            bool demoOn = false;
            if (ds >= 0)
            {
                GameSnap d = DemoSnap(t - ds, dk);
                if (d == null) { lock (demoLock) if (demoStart == ds) demoStart = -1; }
                else { gc = GameColor(d, t, true); demoOn = true; }
            }
            else if (s.GameOn && !deviceOnly)
            {
                GameSnap g = CurrentGame();
                if (g != null && g.Running) gc = GameColor(g, t, false);
            }
            if (gc >= 0) { R = (gc >> 16) & 255; G = (gc >> 8) & 255; B = gc & 255; L = lum; forced = true; }

            // Une démo lancée depuis la page passe par-dessus les réactions (sinon une bascule allumée la cacherait)
            // Device only, or reactions turned off: only the editor's "Test" still shows.
            Overlay ov = demoOn ? null : CurrentOverlay(t, deviceOnly || !s.Reactive);
            if (ov != null)
            {
                int col = ParseHex(ov.Rule.Color);
                bool on = true;
                if (ov.Kind == "Pulsation") on = Math.Floor((t - ov.Start) / 0.15) % 2 == 0;
                else if (ov.Kind == "Clignote tant qu'actif") on = Math.Floor((t - ov.Start) / 0.25) % 2 == 0;
                if (on) { R = (col >> 16) & 255; G = (col >> 8) & 255; B = col & 255; } else { R = G = B = 0; }
                L = lum; forced = true;
            }

            // 6. Envoi : effets à 10 images/s pile, changements imposés presque tout de suite
            R = Clamp(R); G = Clamp(G); B = Clamp(B); L = Math.Max(0, Math.Min(8, L));
            int key = (R << 24) | (G << 16) | (B << 8) | L;
            double now = clock.Elapsed.TotalMilliseconds;
            bool frame = tick % FrameEvery == 0;
            // Toutes les 2 s, la couleur est renvoyée même inchangée : HANDLE + ABS/TC la modifient sur le boîtier lui-même
            bool refresh = frame && now - lastSendMs > 2000;
            if ((key != dev.LastKey && (forced ? now - lastSendMs >= ReactGapMs : frame)) || refresh)
            {
                if (dev.Send((byte)R, (byte)G, (byte)B, (byte)L, refresh)) lastSendMs = now;
            }
            int sent = dev.LastKey;
            ShownColor = !dev.HasSent ? -1 : ((sent & 0xFF) == 0 ? 0 : (int)((uint)sent >> 8));
        }

        // État de référence à la connexion : tout relâché (le joystick au neutre vaut 0), le premier rapport reçu fait donc
        // apparaître les commandes déjà enclenchées. Après un débranchement, les boutons à accrochage et les interrupteurs
        // gardent leur dernier état connu : sinon ils compteraient comme un nouvel appui (une bascule s'inverserait).
        static byte[] Baseline(byte[] before)
        {
            byte[] b = { 1, 0, 0, 0, 0, 0 };
            if (before != null)
                foreach (Cb1Control c in Cb1Layout.Controls)
                    if ((c.Kind == CtlKind.Latch || c.Kind == CtlKind.Position) && !Cb1Layout.IsSpring(c) && c.IsActive(before)) b[c.Byte] |= (byte)(1 << c.Bit);
            return b;
        }

        static bool WhileActive(Cb1Rule rule) { return rule.Action == "Maintien" || rule.Action == "Clignote tant qu'actif"; }

        // Réactions « tant que la commande est active » : déduites à chaque itération de l'état réel des commandes, pour rester
        // justes quand la règle, une option ou la connexion change pendant que la commande est active.
        void SyncHolds(double t)
        {
            List<string> want = null;   // créée seulement s'il y a une telle réaction : ce code tourne 50 fois par seconde
            if (Settings.Reactive && Settings.LedSource != SrcDevice)
                lock (Lock) foreach (Cb1Rule rule in Settings.Rules) if (WhileActive(rule)) { if (want == null) want = new List<string>(); want.Add(rule.Id); }
            if (want != null) want.RemoveAll(id => { Cb1Control c = Cb1Layout.Find(id); return c == null || c.Kind == CtlKind.Pulse || !IsOn(c); });
            lock (reactLock)
            {
                if (holds.Count > 0) foreach (string id in holds.Keys.ToArray()) if (want == null || !want.Contains(id)) holds.Remove(id);
                if (want != null) foreach (string id in want) if (!holds.ContainsKey(id)) holds[id] = t;
            }
        }

        void HandleReport(byte[] r, double t)
        {
            byte[] p = lastReport;
            lastReport = r;
            if (p == null) return;   // premier rapport : on ne connaît pas encore l'état précédent
            foreach (Cb1Control c in Cb1Layout.Controls)
            {
                bool was = c.IsActive(p), isNow = c.IsActive(r);
                if (c.Kind == CtlKind.Button || c.Kind == CtlKind.Pulse || c.Kind == CtlKind.Hat)
                {
                    if (isNow) lock (seenLock) lastSeen[c.Id] = t;
                    if (was == isNow) continue;
                    if (isNow) { LastControl = c.Id; Pressed(c.Id, t, true); OnPress(c, t); }
                }
                else if (c.Kind == CtlKind.Flip)
                {
                    // Même impulsion dans les deux sens : chaque impulsion inverse la position suivie
                    if (was || !isNow) continue;
                    bool up;
                    lock (seenLock) { bool v; flipState.TryGetValue(c.Id, out v); up = !v; flipState[c.Id] = up; lastSeen[c.Id] = t; }
                    if (c.Id == "KILL") Settings.KillUp = up;
                    LastControl = c.Id;
                    Pressed(c.Id, t, true);
                    OnPress(c, t);
                }
                else
                {
                    // Bouton à accrochage ou position d'interrupteur : l'enclencher compte comme un appui
                    if (was == isNow) continue;
                    lock (seenLock) lastSeen[c.Id] = t;
                    if (isNow) { LastControl = c.Id; Pressed(c.Id, t, true); OnPress(c, t); }
                    else if (c.Kind == CtlKind.Latch) { LastControl = c.Id; Pressed(c.Id, t, false); OnPress(c, t); }
                }
            }
        }

        void OnPress(Cb1Control c, double t)
        {
            if (!Settings.Reactive || Settings.LedSource == SrcDevice) return;
            Cb1Rule rule = GetRule(c.Id);
            if (rule == null) return;
            lock (reactLock)
            {
                switch (rule.Action)
                {
                    case "Flash": transients.Add(new Overlay { Rule = rule, Kind = "Flash", Start = t, End = t + 0.3 }); break;
                    case "Pulsation": transients.Add(new Overlay { Rule = rule, Kind = "Pulsation", Start = t, End = t + 0.9 }); break;
                    case "Bascule": if (toggles.ContainsKey(c.Id)) toggles.Remove(c.Id); else toggles[c.Id] = t; break;
                    default:
                        // Maintien / Clignote : voir SyncHolds (un cran de molette ne dure pas : flash)
                        if (c.Kind == CtlKind.Pulse) transients.Add(new Overlay { Rule = rule, Kind = "Flash", Start = t, End = t + 0.3 });
                        break;
                }
            }
        }

        Overlay CurrentOverlay(double t, bool transientsOnly)
        {
            lock (reactLock)
            {
                transients.RemoveAll(o => o.End < t);
                Overlay best = null;
                foreach (Overlay o in transients) if (best == null || o.Start > best.Start) best = o;
                if (transientsOnly) return best;
                foreach (KeyValuePair<string, double> h in holds)
                {
                    Cb1Rule rule = GetRule(h.Key);
                    if (rule != null && (best == null || h.Value > best.Start)) best = new Overlay { Rule = rule, Kind = rule.Action, Start = h.Value };
                }
                foreach (KeyValuePair<string, double> h in toggles)
                {
                    Cb1Rule rule = GetRule(h.Key);
                    if (rule != null && (best == null || h.Value > best.Start)) best = new Overlay { Rule = rule, Kind = "Maintien", Start = h.Value };
                }
                return best;
            }
        }

        static bool Blink(double t, double half) { return Math.Floor(t / half) % 2 == 0; }

        static int Dim(int c, double f)
        {
            return ((int)(((c >> 16) & 255) * f) << 16) | ((int)(((c >> 8) & 255) * f) << 8) | (int)((c & 255) * f);
        }

        // Couleur imposée par le jeu (0xRRGGBB), ou -1 s'il n'y a rien à signaler.
        int GameColor(GameSnap g, double t, bool demo)
        {
            Cb1Settings s = Settings;
            if ((demo || s.GStart) && g.StartGo >= 1) return ParseHex(GetColor("StartGo"));
            if ((demo || s.GStart) && g.StartSet >= 1) return ParseHex(GetColor("StartSet"));
            if ((demo || s.GPit) && g.PitLim >= 1) { int c = ParseHex(GetColor("Pit")); return Blink(t, 0.25) ? c : Dim(c, 0.15); }
            if (demo || s.GFlags)
            {
                // Some games keep the black, white or green flag out for a whole lap or more: shown for a few seconds only,
                // so that it does not hide the other signals.
                if (g.FlagRed >= 1) return Blink(t, 0.2) ? ParseHex(GetColor("FlagRed")) : 0;
                if (g.FlagBlack >= 1 && (demo || t - g.BlackAt < BlackSecs)) return Blink(t, 0.3) ? ParseHex(GetColor("FlagBlack")) : 0xFFFFFF;
                if (g.Checkered >= 1) return Blink(t, 0.3) ? ParseHex(GetColor("Checkered")) : 0;
                if (g.Yellow >= 1) return ParseHex(GetColor("Yellow"));
                if (g.Blue >= 1) { int c = ParseHex(GetColor("Blue")); return Blink(t, 0.5) ? c : Dim(c, 0.15); }
                if (g.FlagWhite >= 1 && (demo || t - g.WhiteAt < WhiteSecs)) return ParseHex(GetColor("FlagWhite"));
                if (g.FlagGreen >= 1 && (demo || t - g.GreenAt < GreenSecs)) return ParseHex(GetColor("FlagGreen"));
            }
            if (demo || s.GBlink)
            {
                // Clignotant ou warning : la couleur et du noir en alternance (jamais l'effet de base entre deux).
                // Certains jeux envoient le voyant qui clignote, d'autres un état fixe : le rythme vient d'ici.
                // Démo : sans prolongation, sinon elle déborderait sur l'étape suivante (ABS) et sur le vrai jeu.
                bool signal = g.Hazard >= 1 || g.Left >= 1 || g.Right >= 1;
                if (signal && !demo) lastBlinkOn = t;
                if (demo ? signal : t - lastBlinkOn < 0.9) return Blink(t, 0.4) ? ParseHex(GetColor("Blink")) : 0;
            }
            if ((demo || s.GSpot) && g.CarNear >= 1) return ParseHex(GetColor("Spot"));
            if ((demo || s.GShift) && g.Shift >= 1) return ParseHex(GetColor("Shift"));   // steady: it only lasts an instant
            if (demo || s.GAbsTc)
            {
                if (g.Abs >= 1) return Blink(t, 0.12) ? ParseHex(GetColor("Abs")) : 0;
                if (g.Tc >= 1) return Blink(t, 0.12) ? ParseHex(GetColor("Tc")) : 0;
            }
            if ((demo || s.GDrs) && g.DrsReady >= 1 && g.DrsOn < 1) return Blink(t, 0.2) ? ParseHex(GetColor("Drs")) : 0;
            if ((demo || s.GEngine) && g.EngineOff >= 1)
            {
                double te = Math.Floor(t * 10) / 10;   // 10 images/s ; pulsation lente (2 s)
                return Dim(ParseHex(GetColor("Engine")), 0.08 + 0.92 * (1 - Math.Cos(2 * Math.PI * te / 2)) / 2);
            }
            if ((demo || s.GFuel) && (g.FuelAlert >= 1 || (g.FuelPct > 0 && g.FuelPct < 8)))
            {
                double tq = Math.Floor(t * 10) / 10;   // 10 images/s comme les effets : le CB1 saccade au-delà
                return Dim(ParseHex(GetColor("Fuel")), 0.15 + 0.85 * (1 - Math.Cos(2 * Math.PI * tq / 1.2)) / 2);
            }
            if ((demo || s.GPark) && g.Park >= 1) return ParseHex(GetColor("Park"));
            return -1;
        }

        // Time to shift up? percent: % of the redline. wasOn: the light is on, it then goes off a little lower so that it does
        // not flicker around the threshold. Never in neutral or reverse, nor in the last gear. SimHub may only know the gears
        // already used: below 4, the number of gears is not trusted.
        public static bool ShiftNow(double rpm, double redline, double maxRpm, string gear, double maxGears, int percent, bool wasOn)
        {
            int n;
            if (!int.TryParse(gear, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1) return false;
            if (maxGears >= 4 && n >= maxGears) return false;
            if (!(redline > 0)) redline = maxRpm * 0.95;              // SimHub's own default
            else if (maxRpm > 0 && redline > maxRpm) redline = maxRpm;   // it could never be reached
            if (!(redline > 0)) return false;
            double at = Math.Max(ShiftMin, Math.Min(ShiftMax, percent)) - (wasOn ? 1.5 : 0);
            return rpm >= redline * at / 100;
        }

        // Démo sans jeu : complète (25 s) ou d'une seule option (3 à 7 s).
        static GameSnap DemoSnap(double e, string key)
        {
            GameSnap h = new GameSnap { Running = true, Game = "Démo" };
            if (key == null)
            {
                if (e < 2) h.StartSet = 1;
                else if (e < 3) h.StartGo = 1;
                else if (e < 4.5) h.PitLim = 1;
                else if (e < 5.5) h.Yellow = 1;
                else if (e < 7) h.Blue = 1;
                else if (e < 8) h.FlagRed = 1;
                else if (e < 9.5) h.FlagBlack = 1;
                else if (e < 10.5) h.FlagWhite = 1;
                else if (e < 11.5) h.FlagGreen = 1;
                else if (e < 13) h.Checkered = 1;
                else if (e < 14.5) h.Left = 1;
                else if (e < 15.5) h.CarNear = 1;
                else if (e < 16.5) h.Shift = 1;
                else if (e < 17.5) h.Abs = 1;
                else if (e < 18.5) h.Tc = 1;
                else if (e < 20) h.DrsReady = 1;
                else if (e < 21.5) h.FuelAlert = 1;
                else if (e < 22.5) h.Park = 1;
                else if (e < 25) h.EngineOff = 1;
                else return null;
                return h;
            }
            // One colour of an option that has several ("c." + colour key)
            if (key.StartsWith("c."))
            {
                if (e >= 3) return null;
                switch (key)
                {
                    case "c.StartSet": h.StartSet = 1; break;
                    case "c.StartGo": h.StartGo = 1; break;
                    case "c.Yellow": h.Yellow = 1; break;
                    case "c.Blue": h.Blue = 1; break;
                    case "c.Checkered": h.Checkered = 1; break;
                    case "c.FlagRed": h.FlagRed = 1; break;
                    case "c.FlagBlack": h.FlagBlack = 1; break;
                    case "c.FlagWhite": h.FlagWhite = 1; break;
                    case "c.FlagGreen": h.FlagGreen = 1; break;
                    case "c.Abs": h.Abs = 1; break;
                    case "c.Tc": h.Tc = 1; break;
                    default: return null;
                }
                return h;
            }
            switch (key)
            {
                case "GStart": if (e >= 3) return null; if (e < 1.8) h.StartSet = 1; else h.StartGo = 1; break;
                case "GPit": if (e >= 3) return null; h.PitLim = 1; break;
                case "GFlags": 
                    if (e >= 7) return null;
                    if (e < 1) h.Yellow = 1;
                    else if (e < 2) h.Blue = 1;
                    else if (e < 3) h.Checkered = 1;
                    else if (e < 4) h.FlagRed = 1;
                    else if (e < 5) h.FlagBlack = 1;
                    else if (e < 6) h.FlagWhite = 1;
                    else h.FlagGreen = 1;
                    break;
                case "GSpot": if (e >= 3) return null; h.CarNear = 1; break;
                case "GShift": if (e >= 3) return null; h.Shift = e % 1.2 < 0.6 ? 1 : 0; break;   // like three gear changes
                case "GDrs": if (e >= 4) return null; if (e < 2.5) h.DrsReady = 1; else h.DrsOn = 1; break;
                case "GBlink": if (e >= 3) return null; h.Left = 1; break;
                case "GAbsTc": if (e >= 3) return null; if (e < 1.5) h.Abs = 1; else h.Tc = 1; break;
                case "GFuel": if (e >= 3.6) return null; h.FuelAlert = 1; break;
                case "GPark": if (e >= 3) return null; h.Park = 1; break;
                case "GEngine": if (e >= 4) return null; h.EngineOff = 1; break;
                default: return null;
            }
            return h;
        }

        static int Clamp(int v) { return v < 0 ? 0 : v > 255 ? 255 : v; }

        public static int ParseHex(string hex)
        {
            int v;
            if (hex != null && int.TryParse(hex.TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return v & 0xFFFFFF;
            return 0xFF0000;
        }
    }
}
