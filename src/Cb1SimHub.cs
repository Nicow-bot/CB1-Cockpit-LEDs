// The CB1 as a SimHub device: a one-LED "PXN CB1" device under SimHub › Devices, so SimHub's own LED
// effects (RPM, flags, ABS, custom formulas...) can drive the box. The CB1 lights all its buttons with a
// single colour, so the device has a single telemetry LED.
//
// How it fits together:
//  - Cb1DeviceDefinition writes a Device Builder definition (device.json) into DevicesDefinitions\User.
//    SimHub reads definitions at startup only, so the first run needs a SimHub restart.
//  - SimHub finds Cb1DeviceExtensionFilter by scanning this DLL and attaches Cb1DeviceExtension to the
//    device. The extension swaps the device's LED driver for Cb1LedDriver (same approach as the AZOM
//    MOZA plugin), because SimHub's built-in HID driver cannot talk to the CB1.
//  - Cb1LedDriver never writes to the hardware: it publishes SimHub's colour to Cb1SimHubFeed, and the
//    engine (Cb1Engine) mixes it with the plugin's own layers according to Cb1Settings.LedSource.
//    The engine stays the only code that sends to the CB1.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Web.Script.Serialization;
using BA63Driver.Interfaces;
using BA63Driver.Mapper;
using GameReaderCommon;
using Newtonsoft.Json.Linq;
using SerialDash;
using SimHub.Plugins;
using SimHub.Plugins.Devices;
using SimHub.Plugins.Devices.DeviceExtensions;
using SimHub.Plugins.OutputPlugins.GraphicalDash.LedModules;
using SimHub.Plugins.OutputPlugins.GraphicalDash.PSE;

namespace PxnCb1
{
    // Last colour computed by SimHub for the CB1 device. Written on SimHub's thread, read by the engine.
    public static class Cb1SimHubFeed
    {
        const double StaleSeconds = 1.5;   // SimHub calls Display() on every data update; silence = not driving

        static int color = -1;             // 0xRRGGBB, brightness applied
        static long stamp;                 // Stopwatch.GetTimestamp() of the last Display(), 0 = never / closed
        static int extensions;             // device extensions alive (the CB1 is added in SimHub)

        public static void Publish(int rgb)
        {
            Interlocked.Exchange(ref color, rgb);
            Interlocked.Exchange(ref stamp, Stopwatch.GetTimestamp());
        }

        // SimHub stopped driving the device (disabled, removed, closing).
        public static void Stop() { Interlocked.Exchange(ref stamp, 0L); }

        // The colour SimHub wants now (0 = LED off), or false when SimHub is not driving the device.
        public static bool TryGet(out int rgb)
        {
            rgb = Interlocked.CompareExchange(ref color, 0, 0);
            long t = Interlocked.Read(ref stamp);
            return t != 0 && rgb >= 0 && (Stopwatch.GetTimestamp() - t) / (double)Stopwatch.Frequency < StaleSeconds;
        }

        public static bool DeviceAdded { get { return Interlocked.CompareExchange(ref extensions, 0, 0) > 0; } }
        public static volatile bool AttachFailed;
        internal static void ExtensionUp() { Interlocked.Increment(ref extensions); }
        internal static void ExtensionDown() { Interlocked.Decrement(ref extensions); Stop(); }
    }

    // The SimHub device definition (Device Builder format, SimHub 9.11.8 or later).
    public static class Cb1DeviceDefinition
    {
        public const string Guid = "4351ca09-fbb7-42e1-9544-84a0fab47a0d";   // never change: saved devices refer to it
        public const string FolderName = "PXN CB1";
        const int Vid = 0x36E6, Pid = 0x8001;

        // VID/PID are the CB1's own, so SimHub offers the device when the box is plugged in. The HID usage
        // is SimHub's standard LED protocol (0xFF00 / 0x77): SimHub's built-in driver only opens an interface
        // with that usage, which the CB1 does not expose, so it never writes to the box. The extension
        // replaces that driver anyway.
        const string Json =
@"{
  ""DescriptorUniqueId"": """ + Guid + @""",
  ""SchemaVersion"": 1,
  ""MinimumSimHubVersion"": ""9.11.8"",
  ""DeviceDescription"": {
    ""BrandName"": ""PXN"",
    ""ProductName"": ""CB1""
  },
  ""LedsFeature"": {
    ""IsIndividualLedsSectionEnabled"": false,
    ""PhysicalLedsMappings"": {
      ""Items"": [
        { ""SourceRole"": 1, ""SourceIndex"": 0, ""RepeatCount"": 1, ""RepeatMode"": 1 }
      ]
    },
    ""LogicalTelemetryLeds"": {
      ""LedCount"": 1,
      ""Segments"": [],
      ""IsEnabled"": true
    },
    ""IsEnabled"": true
  },
  ""HardwareInterface"": {
    ""HardwareInterface"": {
      ""TypeName"": ""LedsStandardHIDProtocol"",
      ""IsSerialNumberPickerEnabled"": false,
      ""HIDUsagePage"": ""0xFF00"",
      ""HIDUsage"": ""0x77"",
      ""HIDReportId"": ""0x68"",
      ""HIDReportSize"": 64,
      ""DeviceDetection"": {
        ""Vid"": ""0x36E6"",
        ""Pid"": ""0x8001""
      }
    }
  },
  ""IsLocked"": true
}
";

        // True when Deploy() wrote the file during this session: SimHub only sees it after a restart.
        public static bool WrittenThisSession { get; private set; }

        // True when device.json could not be written (SimHub folder not writable): a restart would not help.
        public static bool DeployFailed;

        public static string Dir
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DevicesDefinitions", "User", FolderName); }
        }

        public static bool IsOurs(string deviceTypeId)
        {
            return deviceTypeId != null && deviceTypeId.StartsWith(Guid, StringComparison.OrdinalIgnoreCase);
        }

        // Writes device.json if it is missing or describes something else. Returns true when it wrote.
        public static bool Deploy()
        {
            string path = Path.Combine(Dir, "device.json");
            bool write = !File.Exists(path) || !IsCurrent(path);
            if (write)
            {
                Directory.CreateDirectory(Dir);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, Json);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                WrittenThisSession = true;
            }
            EnsureThumbnail();
            return write;
        }

        // Device picture: SimHub shows the thumbnail.png next to device.json (embedded in this DLL by
        // build.cmd from assets\pxn-cb1-thumbnail.png). Cosmetic, so it never fails the deployment.
        const string ThumbnailResource = "PxnCb1.thumbnail.png";

        static void EnsureThumbnail()
        {
            try
            {
                using (Stream s = typeof(Cb1DeviceDefinition).Assembly.GetManifestResourceStream(ThumbnailResource))
                {
                    if (s == null) return;
                    byte[] png;
                    using (MemoryStream m = new MemoryStream()) { s.CopyTo(m); png = m.ToArray(); }
                    string path = Path.Combine(Dir, "thumbnail.png");
                    if (File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(png)) return;
                    File.WriteAllBytes(path, png);
                }
            }
            catch { }
        }

        // Compares meaningful fields only: SimHub may re-save the file in its own format.
        static bool IsCurrent(string path)
        {
            try
            {
                Dictionary<string, object> j = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(path));
                return string.Equals(Convert.ToString(j["DescriptorUniqueId"]), Guid, StringComparison.OrdinalIgnoreCase)
                    && Convert.ToInt32(Get(j, "LedsFeature", "LogicalTelemetryLeds", "LedCount")) == 1
                    && HexEquals(Get(j, "HardwareInterface", "HardwareInterface", "DeviceDetection", "Vid"), Vid)
                    && HexEquals(Get(j, "HardwareInterface", "HardwareInterface", "DeviceDetection", "Pid"), Pid);
            }
            catch { return false; }
        }

        static object Get(Dictionary<string, object> j, params string[] keys)
        {
            object o = j;
            foreach (string k in keys) o = ((Dictionary<string, object>)o)[k];
            return o;
        }

        static bool HexEquals(object o, int expected)
        {
            string s = Convert.ToString(o).Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) s = s.Substring(2);
            int v;
            return int.TryParse(s, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out v) && v == expected;
        }

        // 1 = SimHub has loaded the definition, 0 = not (restart needed), -1 = cannot tell.
        public static int LoadedInSimHub(PluginManager pm)
        {
            try
            {
                if (pm == null) return -1;
                DevicesPlugin dp = pm.GetPlugin<DevicesPlugin>();
                if (dp == null || dp.DevicesPluginSettings == null || dp.DevicesPluginSettings.DeviceDescriptors == null) return -1;
                return dp.DevicesPluginSettings.DeviceDescriptors.Any(d => d != null && IsOurs(d.DeviceTypeID)) ? 1 : 0;
            }
            catch { return -1; }
        }
    }

    // Found by SimHub's assembly scan: attaches our extension to the PXN CB1 device.
    public class Cb1DeviceExtensionFilter : IDeviceExtensionFilter
    {
        public IEnumerable<Type> GetExtensionsTypes(DeviceInstance device)
        {
            string id = device != null && device.DeviceDescriptor != null ? device.DeviceDescriptor.DeviceTypeID : null;
            if (Cb1DeviceDefinition.IsOurs(id)) return new[] { typeof(Cb1DeviceExtension) };
            return new Type[0];
        }
    }

    // Lives as long as the device in SimHub (across plugin reloads), so it never keeps a reference
    // to a plugin instance: everything goes through Cb1LedsPlugin.Current and Cb1SimHubFeed.
    public class Cb1DeviceExtension : DeviceExtension
    {
        static readonly PropertyInfo DriverProp = typeof(LedModuleSettings).GetProperty("DeviceDriver", BindingFlags.Public | BindingFlags.Instance);
        static readonly MethodInfo DriverSetter = DriverProp == null ? null : DriverProp.GetSetMethod(true);

        Cb1LedDriver driver;
        LedModuleSettings injectedInto;
        object originalDriver;
        bool gaveUp, up;

        public override string ExtentionTabTitle { get { return Cb1LedsPlugin.Title; } }

        public override void Init(PluginManager pluginManager)
        {
            gaveUp = false;   // device loaded again: try again
            if (!up) { up = true; Cb1SimHubFeed.ExtensionUp(); }
        }

        public override void End(PluginManager pluginManager)
        {
            Restore();
            if (up) { up = false; Cb1SimHubFeed.ExtensionDown(); }
        }

        // Not in Init: SimHub loads the LED module's saved settings after Init, with its own driver in place.
        public override void DataUpdate(PluginManager pluginManager, ref GameData data)
        {
            if (driver == null && !gaveUp) Inject();
            if (driver != null) driver.UpdateConnection();
        }

        void Inject()
        {
            try
            {
                if (DriverSetter == null) { GiveUp(); return; }
                foreach (object o in LinkedDevice.GetInstances())
                {
                    LedModuleDevice lmd = o as LedModuleDevice;
                    if (lmd == null || lmd.ledModuleSettings == null) continue;
                    Cb1LedDriver d = new Cb1LedDriver();
                    d.LedModuleSettings = lmd.ledModuleSettings;
                    originalDriver = DriverProp.GetValue(lmd.ledModuleSettings, null);
                    DriverSetter.Invoke(lmd.ledModuleSettings, new object[] { d });
                    injectedInto = lmd.ledModuleSettings;
                    driver = d;
                    Cb1SimHubFeed.AttachFailed = false;
                    return;
                }
            }
            catch { GiveUp(); }
        }

        // This SimHub's LED module cannot take our driver: shown on the plugin page.
        void GiveUp()
        {
            gaveUp = true;
            Cb1SimHubFeed.AttachFailed = true;
        }

        // Gives SimHub its own driver back, unless something replaced ours in the meantime.
        void Restore()
        {
            try
            {
                if (injectedInto != null && driver != null && DriverSetter != null && ReferenceEquals(DriverProp.GetValue(injectedInto, null), driver))
                    DriverSetter.Invoke(injectedInto, new object[] { originalDriver });
            }
            catch { }
            injectedInto = null; originalDriver = null; driver = null;
            Cb1SimHubFeed.Stop();
        }

        public override void LoadDefaultSettings() { }
        public override JToken GetSettings() { return new JObject(); }
        public override void SetSettings(JToken settings, bool isDefault) { }
        public override System.Windows.Controls.Control CreateSettingControl() { return new Cb1DeviceTab(); }
        public override IEnumerable<DynamicButtonAction> GetDynamicButtonActions() { return new DynamicButtonAction[0]; }
    }

    // SimHub's LED pipeline calls Display() with the computed colours; we keep the single LED's colour.
    public class Cb1LedDriver : ILedDeviceManager
    {
        static readonly Color[] None = new Color[0];
        LedDeviceState lastState = LedStateCompat.Create(None, None, None, None, None, None, 1, 1, 1, 1);
        bool wasConnected;

        public LedModuleSettings LedModuleSettings { get; set; }
        public LedDeviceState LastState { get { return lastState; } }

        public event EventHandler BeforeDisplay;
        public event EventHandler AfterDisplay;
        public event EventHandler OnConnect;
        public event EventHandler OnDisconnect;
#pragma warning disable 67   // required by the interface, never raised
        public event EventHandler OnError;
#pragma warning restore 67

        // The CB1 is "connected" when the plugin has it open.
        public bool IsConnected()
        {
            Cb1LedsPlugin p = Cb1LedsPlugin.Current;
            Cb1Engine e = p == null ? null : p.Engine;
            return e != null && e.Connected;
        }

        // Called on every SimHub data update: SimHub needs the events to notice (re)connections.
        internal void UpdateConnection()
        {
            bool c = IsConnected();
            if (c == wasConnected) return;
            wasConnected = c;
            EventHandler h = c ? OnConnect : OnDisconnect;
            if (h != null) h(this, EventArgs.Empty);
        }

        // SimHub 9.11 and older: Display() has no overrideState. Must stay public virtual so the runtime can
        // bind it to that older interface method.
        public virtual void Display(Func<Color[]> leds, Func<Color[]> buttons, Func<Color[]> encoders, Func<Color[]> matrix, Func<Color[]> rawState,
            bool forceRefresh, Func<object> extraData = null, double rpmBrightness = 1.0, double buttonsBrightness = 1.0, double encodersBrightness = 1.0, double matrixBrightness = 1.0)
        {
            Display(leds, buttons, encoders, matrix, rawState, null, forceRefresh, extraData, rpmBrightness, buttonsBrightness, encodersBrightness, matrixBrightness);
        }

        public void Display(Func<Color[]> leds, Func<Color[]> buttons, Func<Color[]> encoders, Func<Color[]> matrix, Func<Color[]> rawState, Func<Color[]> overrideState,
            bool forceRefresh, Func<object> extraData = null, double rpmBrightness = 1.0, double buttonsBrightness = 1.0, double encodersBrightness = 1.0, double matrixBrightness = 1.0)
        {
            EventHandler before = BeforeDisplay;
            if (before != null) before(this, EventArgs.Empty);
            try
            {
                Color[] l = Call(leds), b = Call(buttons), en = Call(encoders), m = Call(matrix), raw = Call(rawState), ov = Call(overrideState);
                lastState = LedStateCompat.Create(l, b, en, m, raw, ov, rpmBrightness, buttonsBrightness, encodersBrightness, matrixBrightness);

                // One physical LED: the telemetry LED, then the "individual LEDs" and dashboard override layers on top
                Color c = l.Length > 0 ? l[0] : Color.Empty;
                if (raw.Length > 0 && raw[0].A != 0) c = raw[0];
                if (ov.Length > 0 && ov[0].A != 0) c = ov[0];
                double k = Math.Max(0, Math.Min(1, rpmBrightness)) * c.A / 255.0;
                Cb1SimHubFeed.Publish(((int)Math.Round(c.R * k) << 16) | ((int)Math.Round(c.G * k) << 8) | (int)Math.Round(c.B * k));
            }
            finally
            {
                EventHandler after = AfterDisplay;
                if (after != null) after(this, EventArgs.Empty);
            }
        }

        static Color[] Call(Func<Color[]> f)
        {
            if (f == null) return None;
            Color[] c = f();
            return c ?? None;
        }

        // SimHub calls Close() on every tick while the device is disabled.
        public void Close() { Cb1SimHubFeed.Stop(); }

        public string GetSerialNumber() { return "CB1"; }
        public string GetFirmwareVersion() { return ""; }
        public object GetDriverInstance() { return this; }
        public void ResetDetection() { }
        public void SerialPortCanBeScanned(object sender, SerialDashController.ScanArgs e) { }
        public IPhysicalMapper GetPhysicalMapper() { return new NeutralLedsMapper(); }
        public ILedDriverBase GetLedDriver() { return null; }
    }

    // LedDeviceState's constructor gained an overrideState parameter in SimHub 9.12: a direct "new" compiled
    // against one version fails on the other, so the constructor is looked up by parameter name at runtime.
    static class LedStateCompat
    {
        static readonly string[] Names = { "ledsState", "buttonsState", "encodersState", "matrixState", "rawState", "overrideState",
            "rpmBrightness", "buttonsBrightness", "encodersBrightness", "matrixBrightness" };
        static readonly ConstructorInfo Ctor = typeof(LedDeviceState).GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();

        public static LedDeviceState Create(Color[] leds, Color[] buttons, Color[] encoders, Color[] matrix, Color[] raw, Color[] ov,
            double rpmB, double buttonsB, double encodersB, double matrixB)
        {
            object[] ours = { leds, buttons, encoders, matrix, raw, ov, rpmB, buttonsB, encodersB, matrixB };
            ParameterInfo[] ps = Ctor.GetParameters();
            object[] args = new object[ps.Length];
            for (int i = 0; i < ps.Length; i++)
            {
                int k = Array.IndexOf(Names, ps[i].Name);
                if (k >= 0 && ps[i].ParameterType.IsInstanceOfType(ours[k])) args[i] = ours[k];
                else if (ps[i].HasDefaultValue) args[i] = ps[i].DefaultValue;
                else args[i] = ps[i].ParameterType.IsValueType ? Activator.CreateInstance(ps[i].ParameterType) : null;
            }
            return (LedDeviceState)Ctor.Invoke(args);
        }
    }
}
