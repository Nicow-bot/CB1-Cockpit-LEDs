// Plugin SimHub « CB1 LEDs » : pilote l'éclairage du PXN CB1 (couleur, effets, réactions aux boutons, couleurs selon le jeu).
// Projet indépendant, non affilié à PXN. Remplace l'ancien outil externe et le plugin « CB1 LEDs Bridge ».
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq.Expressions;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using GameReaderCommon;
using SimHub.Plugins;
using Expression = System.Linq.Expressions.Expression;   // not System.Windows.Expression

[assembly: System.Reflection.AssemblyVersion("1.4.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.4.0.0")]
[assembly: System.Reflection.AssemblyTitle("CB1 Cockpit LEDs")]
[assembly: System.Reflection.AssemblyProduct("CB1 Cockpit LEDs")]

namespace PxnCb1
{
    [PluginDescription("Lighting for the PXN CB1 button box: colour, effects, button reactions and game colours. Independent project, not affiliated with PXN.")]
    [PluginAuthor("CB1 Cockpit LEDs")]
    [PluginName(Cb1LedsPlugin.Title)]
    public class Cb1LedsPlugin : IPlugin, IDataPlugin, IWPFSettingsV2
    {
        const string ParkingBrakeEts2 = "DataCorePlugin.GameRawData.TruckValues.CurrentValues.MotorValues.BrakeValues.ParkingBrake";

        public PluginManager PluginManager { get; set; }
        public Cb1Settings Settings;
        public Cb1Engine Engine;
        long lastGame;   // Stopwatch.GetTimestamp()
        long engineOffSince;   // same clock, 0 = engine running or ignition off
        bool shiftOn;

        // Running plugin instance, for the SimHub device extension (which outlives plugin reloads).
        static volatile Cb1LedsPlugin current;
        public static Cb1LedsPlugin Current { get { return current; } }

        public ImageSource PictureIcon { get { return MakeIcon(); } }
        public const string Title = "CB1 Cockpit LEDs";
        public string LeftMenuTitle { get { return Title; } }

        public void Init(PluginManager pluginManager)
        {
            if (Engine != null) { Engine.Stop(); Engine = null; }
            try { Settings = this.ReadCommonSettings<Cb1Settings>("GeneralSettings", () => new Cb1Settings()); } catch { Settings = null; BackupSettings(); }
            if (Settings == null) Settings = new Cb1Settings();   // fichier de réglages illisible : valeurs par défaut
            if (Settings.Rules == null) Settings.Rules = new List<Cb1Rule>();
            Settings.Rules.RemoveAll(r => r == null || string.IsNullOrEmpty(r.Id));
            ImportLegacy();   // before the checks below, so that imported values are checked too
            foreach (Cb1Rule r in Settings.Rules)
            {
                if (string.IsNullOrEmpty(r.Color)) r.Color = "FF0000";
                if (Array.IndexOf(Cb1Engine.Actions, r.Action) < 0) r.Action = "Flash";
            }
            if (Array.IndexOf(Cb1Engine.Effects, Settings.Effect) < 0) Settings.Effect = "Fixe";
            Settings.R = Clamp(Settings.R, 0, 255); Settings.G = Clamp(Settings.G, 0, 255); Settings.B = Clamp(Settings.B, 0, 255);
            Settings.Bright = Clamp(Settings.Bright, 0, 8);
            Settings.Speed = Clamp(Settings.Speed, 1, 10);
            if (Settings.Colors == null) Settings.Colors = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(Settings.Lang)) Settings.Lang = "auto";
            if (Array.IndexOf(Cb1Engine.Sources, Settings.LedSource) < 0) Settings.LedSource = Cb1Engine.SrcPlugin;
            if (Settings.Labels == null) Settings.Labels = new Dictionary<string, Dictionary<string, string>>();
            foreach (string k in new List<string>(Settings.Labels.Keys)) if (Settings.Labels[k] == null) Settings.Labels.Remove(k);
            if (Array.IndexOf(Cb1Overlay.Modes, Settings.OverlayMode) < 0) Settings.OverlayMode = Cb1Overlay.Modes[0];
            if (Cb1Layout.Find(Settings.OverlayKey ?? "") == null) Settings.OverlayKey = "TALK";
            Settings.OverlayScale = Math.Max(0.5, Math.Min(2.0, Settings.OverlayScale > 0 ? Settings.OverlayScale : 1.0));
            Settings.OverlayOpacity = Math.Max(0.0, Math.Min(1.0, Settings.OverlayOpacity));
            Settings.OverlaySeconds = Math.Max(1, Math.Min(15, Settings.OverlaySeconds));
            Loc.Set(Settings.Lang);   // the device tab in SimHub › Devices can be shown before this plugin's page
            DeployDeviceDefinition();
            Engine = new Cb1Engine(Settings);
            Engine.Start();
            current = this;
            try { Cb1Overlay.Start(); } catch { }   // the overlay must never stop the plugin from loading
        }

        public void End(PluginManager pluginManager)
        {
            if (current == this) current = null;
            try { Cb1Overlay.Stop(); } catch { }
            if (Engine != null) Engine.Stop();
            Save();
        }

        static int Clamp(int v, int min, int max) { return Math.Max(min, Math.Min(max, v)); }

        // Settings that cannot be read are replaced by the defaults, and the next save overwrites the file: keep a copy.
        static void BackupSettings()
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PluginsData", "Common", "Cb1LedsPlugin.GeneralSettings.json");
                if (File.Exists(path)) File.Copy(path, path + ".bak", true);
            }
            catch { }
        }

        // A failure here (read-only SimHub folder...) only loses the SimHub device, never the plugin.
        void DeployDeviceDefinition()
        {
            try { Cb1DeviceDefinition.Deploy(); Cb1DeviceDefinition.DeployFailed = false; }
            catch { Cb1DeviceDefinition.DeployFailed = true; }
        }

        // False when the file could not be written (locked, disk full...): never an exception, it would reach SimHub.
        public bool Save()
        {
            if (Settings == null) return true;
            object lk = Engine != null ? Engine.Lock : new object();
            try { lock (lk) this.SaveCommonSettings("GeneralSettings", Settings); return true; }
            catch { return false; }
        }

        public System.Windows.Controls.Control GetWPFSettingsControl(PluginManager pluginManager)
        {
            return new Cb1SettingsControl(this);
        }

        // Appelé à chaque mise à jour des données de jeu : on en garde un instantané, 30 fois par seconde au plus.
        public void DataUpdate(PluginManager pluginManager, ref GameData data)
        {
            if (Engine == null) return;
            long now = Stopwatch.GetTimestamp();
            if ((now - lastGame) * 1000.0 / Stopwatch.Frequency < 33) return;
            lastGame = now;
            try
            {
                GameSnap g = new GameSnap();
                g.Running = data.GameRunning && !data.GamePaused && !data.GameInMenu;
                g.Launched = data.GameRunning;
                g.Game = data.GameName ?? "";
                StatusDataBase d = data.NewData;
                if (!g.Running) { engineOffSince = 0; shiftOn = false; }
                if (g.Running && d != null)
                {
                    g.StartSet = F.StartLightsSet(d); g.StartGo = F.StartLightsGo(d);
                    g.PitLim = F.PitLimiterOn(d);
                    g.Checkered = F.Flag_Checkered(d); g.Yellow = F.Flag_Yellow(d); g.Blue = F.Flag_Blue(d);
                    g.FlagRed = F.Flag_Red(d); g.FlagBlack = F.Flag_Black(d); g.FlagWhite = F.Flag_White(d); g.FlagGreen = F.Flag_Green(d);
                    g.CarNear = F.SpotterCarLeft(d) >= 1 || F.SpotterCarRight(d) >= 1 ? 1 : 0;
                    g.DrsReady = F.DRSAvailable(d); g.DrsOn = F.DRSEnabled(d);
                    g.Lights = F.HeadlightsActive(d) >= 1 || F.LowBeamActive(d) >= 1 ? 1 : 0;
                    g.HighBeam = F.HighBeamActive(d); g.LightFlash = F.HeadlightFlashActive(d); g.RainLight = F.RainLightsActive(d);
                    g.Wipers = F.WipersActive(d) >= 1 || F.WiperLevel(d) >= 1 ? 1 : 0;
                    g.Cruise = F.CruiseControlActive(d); g.Ignition = F.EngineIgnitionOn(d);
                    g.Left = F.TurnIndicatorLeft(d); g.Right = F.TurnIndicatorRight(d); g.Hazard = F.HazardLightsActive(d);
                    g.Abs = F.ABSActive(d); g.Tc = F.TCActive(d);
                    g.FuelAlert = F.CarSettings_FuelAlertActive(d); g.FuelPct = F.FuelPercent(d);
                    // Out of fuel: the engine cannot start, the fuel alert is what matters
                    bool empty = F.MaxFuel(d) > 0 && g.FuelPct < 1;   // no tank size: fuel level unknown
                    // The rpm check covers games that report the ignition but not "engine started"
                    g.EngineOff = SteadyEngineOff(!empty && F.EngineIgnitionOn(d) >= 1 && F.EngineStarted(d) < 1 && F.Rpms(d) < 100, now) ? 1 : 0;
                    double redline = F.CarSettings_CurrentGearRedLineRPM(d);
                    if (!(redline > 0)) redline = F.CarSettings_RedLineRPM(d);
                    shiftOn = Cb1Engine.ShiftNow(F.Rpms(d), redline, F.MaxRpm(d), d.Gear, F.CarSettings_MaxGears(d), Settings.ShiftPercent, shiftOn);
                    g.Shift = shiftOn ? 1 : 0;
                    g.Park = F.ParkingBrakeActive(d);
                    if (g.Park < 1 && (Settings.GPark || (Settings.OverlayOn && Settings.OverlayCarState)))
                    {
                        object park = null;
                        try { park = pluginManager.GetPropertyValue(ParkingBrakeEts2); } catch { }
                        g.Park = N(park);
                    }
                }
                Engine.SetGame(g);
            }
            catch { }
        }

        // Ignition on and engine off for at least 0.5 s: no false flash while a session loads or the starter turns.
        bool SteadyEngineOff(bool off, long now)
        {
            if (!off) { engineOffSince = 0; return false; }
            if (engineOffSince == 0) engineOffSince = now;
            return (now - engineOffSince) / (double)Stopwatch.Frequency >= 0.5;
        }

        static double N(object o)
        {
            if (o == null) return 0;
            try { return Convert.ToDouble(o, CultureInfo.InvariantCulture); } catch { return 0; }
        }

        // Reprise unique des réglages de l'ancien outil, s'ils ont été déposés dans PluginsData\CB1Leds-import.json.
        void ImportLegacy()
        {
            if (Settings.Imported) return;
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PluginsData", "CB1Leds-import.json");
                if (!File.Exists(path)) return;
                System.Web.Script.Serialization.JavaScriptSerializer js = new System.Web.Script.Serialization.JavaScriptSerializer();
                Dictionary<string, object> j = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(path));
                Settings.R = GetInt(j, "R", Settings.R); Settings.G = GetInt(j, "G", Settings.G); Settings.B = GetInt(j, "B", Settings.B);
                Settings.Bright = GetInt(j, "Bright", Settings.Bright); Settings.Speed = GetInt(j, "Speed", Settings.Speed);
                if (j.ContainsKey("Effect") && j["Effect"] != null) Settings.Effect = j["Effect"].ToString();
                Settings.Reactive = GetBool(j, "Reactive", Settings.Reactive); Settings.GameOn = GetBool(j, "GameOn", Settings.GameOn);
                Settings.GStart = GetBool(j, "GStart", true); Settings.GPit = GetBool(j, "GPit", true); Settings.GFlags = GetBool(j, "GFlags", true);
                Settings.GBlink = GetBool(j, "GBlink", true); Settings.GAbsTc = GetBool(j, "GAbsTc", true); Settings.GFuel = GetBool(j, "GFuel", true);
                Settings.GPark = GetBool(j, "GPark", true);
                if (j.ContainsKey("Rules") && j["Rules"] is IEnumerable)
                {
                    foreach (object o in (IEnumerable)j["Rules"])
                    {
                        Dictionary<string, object> r = o as Dictionary<string, object>;
                        if (r == null || !r.ContainsKey("Id")) continue;
                        string id = Cb1Layout.FromLegacyId(Convert.ToString(r["Id"]));
                        if (id == null) continue;
                        Cb1Rule rule = new Cb1Rule { Id = id };
                        if (r.ContainsKey("Color") && r["Color"] != null) rule.Color = r["Color"].ToString();
                        if (r.ContainsKey("Action") && r["Action"] != null) rule.Action = r["Action"].ToString();
                        Settings.Rules.RemoveAll(x => x.Id == id);
                        Settings.Rules.Add(rule);
                    }
                }
                Settings.Imported = true;
                this.SaveCommonSettings("GeneralSettings", Settings);
            }
            catch { }
        }

        static int GetInt(Dictionary<string, object> j, string k, int def)
        {
            if (!j.ContainsKey(k) || j[k] == null) return def;
            try { return Convert.ToInt32(j[k], CultureInfo.InvariantCulture); } catch { return def; }
        }

        static bool GetBool(Dictionary<string, object> j, string k, bool def)
        {
            if (!j.ContainsKey(k) || j[k] == null) return def;
            try { return Convert.ToBoolean(j[k], CultureInfo.InvariantCulture); } catch { return def; }
        }

        // Icône du menu de gauche (24 x 24, blanc) : le boîtier et ses boutons.
        static ImageSource MakeIcon()
        {
            DrawingGroup g = new DrawingGroup();
            g.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 24, 24))));
            g.Children.Add(new GeometryDrawing(null, new Pen(Brushes.White, 1.6), new RectangleGeometry(new Rect(3.5, 2.5, 17, 19), 3, 3)));
            for (int i = 0; i < 6; i++)
                g.Children.Add(new GeometryDrawing(Brushes.White, null, new EllipseGeometry(new Point(8.5 + (i % 2) * 7, 7.5 + (i / 2) * 4.5), 1.7, 1.7)));
            DrawingImage img = new DrawingImage(g);
            img.Freeze();
            return img;
        }
    }

    // SimHub's game data, looked up by name once: many of these properties only exist in recent SimHub versions, and reading
    // a missing one directly would stop DataUpdate as a whole (MissingMethodException). Here a missing one reads as 0.
    static class F
    {
        public static readonly Func<StatusDataBase, double> StartLightsSet = Get("StartLightsSet");
        public static readonly Func<StatusDataBase, double> StartLightsGo = Get("StartLightsGo");
        public static readonly Func<StatusDataBase, double> PitLimiterOn = Get("PitLimiterOn");
        public static readonly Func<StatusDataBase, double> Flag_Checkered = Get("Flag_Checkered");
        public static readonly Func<StatusDataBase, double> Flag_Yellow = Get("Flag_Yellow");
        public static readonly Func<StatusDataBase, double> Flag_Blue = Get("Flag_Blue");
        public static readonly Func<StatusDataBase, double> Flag_Red = Get("Flag_Red");
        public static readonly Func<StatusDataBase, double> Flag_Black = Get("Flag_Black");
        public static readonly Func<StatusDataBase, double> Flag_White = Get("Flag_White");
        public static readonly Func<StatusDataBase, double> Flag_Green = Get("Flag_Green");
        public static readonly Func<StatusDataBase, double> SpotterCarLeft = Get("SpotterCarLeft");
        public static readonly Func<StatusDataBase, double> SpotterCarRight = Get("SpotterCarRight");
        public static readonly Func<StatusDataBase, double> DRSAvailable = Get("DRSAvailable");
        public static readonly Func<StatusDataBase, double> DRSEnabled = Get("DRSEnabled");
        public static readonly Func<StatusDataBase, double> HeadlightsActive = Get("HeadlightsActive");
        public static readonly Func<StatusDataBase, double> LowBeamActive = Get("LowBeamActive");
        public static readonly Func<StatusDataBase, double> HighBeamActive = Get("HighBeamActive");
        public static readonly Func<StatusDataBase, double> HeadlightFlashActive = Get("HeadlightFlashActive");
        public static readonly Func<StatusDataBase, double> RainLightsActive = Get("RainLightsActive");
        public static readonly Func<StatusDataBase, double> WipersActive = Get("WipersActive");
        public static readonly Func<StatusDataBase, double> WiperLevel = Get("WiperLevel");
        public static readonly Func<StatusDataBase, double> CruiseControlActive = Get("CruiseControlActive");
        public static readonly Func<StatusDataBase, double> EngineIgnitionOn = Get("EngineIgnitionOn");
        public static readonly Func<StatusDataBase, double> TurnIndicatorLeft = Get("TurnIndicatorLeft");
        public static readonly Func<StatusDataBase, double> TurnIndicatorRight = Get("TurnIndicatorRight");
        public static readonly Func<StatusDataBase, double> HazardLightsActive = Get("HazardLightsActive");
        public static readonly Func<StatusDataBase, double> ABSActive = Get("ABSActive");
        public static readonly Func<StatusDataBase, double> TCActive = Get("TCActive");
        public static readonly Func<StatusDataBase, double> CarSettings_FuelAlertActive = Get("CarSettings_FuelAlertActive");
        public static readonly Func<StatusDataBase, double> FuelPercent = Get("FuelPercent");
        public static readonly Func<StatusDataBase, double> MaxFuel = Get("MaxFuel");
        public static readonly Func<StatusDataBase, double> EngineStarted = Get("EngineStarted");
        public static readonly Func<StatusDataBase, double> Rpms = Get("Rpms");
        public static readonly Func<StatusDataBase, double> MaxRpm = Get("MaxRpm");
        public static readonly Func<StatusDataBase, double> CarSettings_CurrentGearRedLineRPM = Get("CarSettings_CurrentGearRedLineRPM");
        public static readonly Func<StatusDataBase, double> CarSettings_RedLineRPM = Get("CarSettings_RedLineRPM");
        public static readonly Func<StatusDataBase, double> CarSettings_MaxGears = Get("CarSettings_MaxGears");
        public static readonly Func<StatusDataBase, double> ParkingBrakeActive = Get("ParkingBrakeActive");

        internal static Func<StatusDataBase, double> Get(string name)
        {
            try
            {
                PropertyInfo p = typeof(StatusDataBase).GetProperty(name);
                if (p == null) return x => 0;
                ParameterExpression d = Expression.Parameter(typeof(StatusDataBase), "d");
                Expression v = Expression.Property(d, p);
                Type inner = Nullable.GetUnderlyingType(p.PropertyType);
                if (inner != null) v = Expression.Coalesce(v, Expression.Default(inner));
                return Expression.Lambda<Func<StatusDataBase, double>>(Expression.Convert(v, typeof(double)), d).Compile();
            }
            catch { return x => 0; }   // no longer a number
        }
    }
}
