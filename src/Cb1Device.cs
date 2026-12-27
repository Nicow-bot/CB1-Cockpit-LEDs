// Accès USB au PXN CB1 : recherche de l'interface HID, envoi de la couleur, lecture des boutons.
// Commande couleur : 64 octets « 24 20 R G B Luminosité(0-8) » + zéros, par WriteFile.
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace PxnCb1
{
    public class Cb1Device : IDisposable
    {
        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
        [DllImport("setupapi.dll", SetLastError = true)] static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr enumerator, IntPtr hwnd, uint flags);
        [DllImport("setupapi.dll", SetLastError = true)] static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr devInfo, ref Guid g, uint index, ref SP_DEVICE_INTERFACE_DATA data);
        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref SP_DEVICE_INTERFACE_DATA data, IntPtr detail, int size, out int required, IntPtr devInfo);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sa, uint creation, uint flags, IntPtr template);
        [DllImport("kernel32.dll")] static extern bool CancelIoEx(SafeFileHandle h, IntPtr overlapped);

        [StructLayout(LayoutKind.Sequential)]
        struct SP_DEVICE_INTERFACE_DATA { public int cbSize; public Guid InterfaceClassGuid; public int Flags; public IntPtr Reserved; }

        // Chemin de l'interface « manette » du CB1 (VID 36E6, PID 8001, interface 1, collection 1), ou null.
        public static string FindPath()
        {
            Guid g; HidD_GetHidGuid(out g);
            IntPtr set = SetupDiGetClassDevs(ref g, IntPtr.Zero, IntPtr.Zero, 0x12); // PRESENT | DEVICEINTERFACE
            if (set == IntPtr.Zero || set == new IntPtr(-1)) return null;
            try
            {
                for (uint i = 0; i < 512; i++)
                {
                    SP_DEVICE_INTERFACE_DATA d = new SP_DEVICE_INTERFACE_DATA();
                    d.cbSize = Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA));
                    if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref d)) break;
                    int req;
                    SetupDiGetDeviceInterfaceDetail(set, ref d, IntPtr.Zero, 0, out req, IntPtr.Zero);
                    if (req <= 0) continue;
                    IntPtr buf = Marshal.AllocHGlobal(req);
                    try
                    {
                        Marshal.WriteInt32(buf, IntPtr.Size == 8 ? 8 : 6);
                        if (SetupDiGetDeviceInterfaceDetail(set, ref d, buf, req, out req, IntPtr.Zero))
                        {
                            string p = Marshal.PtrToStringUni(new IntPtr(buf.ToInt64() + 4));
                            if (p != null && p.ToLowerInvariant().Contains("vid_36e6&pid_8001&mi_01&col01")) return p;
                        }
                    }
                    finally { Marshal.FreeHGlobal(buf); }
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
            return null;
        }

        FileStream wfs;
        volatile FileStream rfs;
        SafeFileHandle rh, wh;
        Thread reader;
        volatile bool reading;
        readonly object wlk = new object();
        int lastKey = -1;

        // Rapports boutons (0x01) reçus, à traiter par le moteur, dans l'ordre (6 premiers octets).
        public readonly ConcurrentQueue<byte[]> Reports = new ConcurrentQueue<byte[]>();

        public bool Connected { get { return wfs != null && reading; } }

        public bool Open()
        {
            Close();
            string path = FindPath();
            if (path == null) return false;
            SafeFileHandle hw = CreateFile(path, 0x40000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (hw.IsInvalid) return false;
            rh = CreateFile(path, 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (rh.IsInvalid) { hw.Dispose(); return false; }
            lock (wlk) { wh = hw; wfs = new FileStream(hw, FileAccess.Write, 64, false); lastKey = -1; }
            // Appuis restés en attente lors du débranchement : ils se joueraient maintenant, en retard
            byte[] old;
            while (Reports.TryDequeue(out old)) { }
            rfs = new FileStream(rh, FileAccess.Read, 64, false);
            reading = true;
            FileStream fs = rfs;
            reader = new Thread(() => ReadLoop(fs));
            reader.IsBackground = true;
            reader.Name = "CB1 lecture";
            reader.Start();
            return true;
        }

        // fs : le flux de cette connexion. Un ancien fil resté bloqué ne doit pas agir sur la connexion suivante.
        void ReadLoop(FileStream fs)
        {
            byte[] buf = new byte[64];
            try
            {
                while (reading && rfs == fs)
                {
                    int n = fs.Read(buf, 0, 64);
                    if (n <= 0) break;
                    if (buf[0] != 0x01 || n < 6) continue;
                    byte[] r = new byte[6];
                    Array.Copy(buf, r, 6);
                    if (Reports.Count < 1000) Reports.Enqueue(r);
                }
            }
            catch { }
            if (rfs == fs) reading = false;
        }

        // force : renvoie même si c'est la couleur déjà envoyée
        public bool Send(byte r, byte g, byte b, byte bright, bool force = false)
        {
            lock (wlk)
            {
                if (wfs == null) return false;
                int key = (r << 24) | (g << 16) | (b << 8) | bright;
                if (key == lastKey && !force) return true;
                byte[] buf = new byte[64];
                buf[0] = 0x24; buf[1] = 0x20; buf[2] = r; buf[3] = g; buf[4] = b; buf[5] = bright;
                try { wfs.Write(buf, 0, 64); wfs.Flush(); lastKey = key; return true; }
                catch { CloseWriter(); return false; }
            }
        }

        public int LastKey { get { return lastKey; } }
        // Vrai si une couleur a été envoyée depuis l'ouverture (une clé valide ne vaut jamais -1 : luminosité <= 8).
        public bool HasSent { get { return lastKey != -1; } }

        void CloseWriter()
        {
            if (wfs != null) { try { wfs.Dispose(); } catch { } wfs = null; }
            wh = null;
            lastKey = -1;
        }

        public void Close()
        {
            reading = false;
            if (rh != null && !rh.IsInvalid && !rh.IsClosed) { try { CancelIoEx(rh, IntPtr.Zero); } catch { } }
            if (reader != null) { try { reader.Join(500); } catch { } reader = null; }
            // Débloque un envoi en cours si le boîtier ne répond plus, avant de prendre le verrou d'écriture
            SafeFileHandle w = wh;
            if (w != null && !w.IsInvalid && !w.IsClosed) { try { CancelIoEx(w, IntPtr.Zero); } catch { } }
            lock (wlk) { CloseWriter(); }
            if (rfs != null) { try { rfs.Dispose(); } catch { } rfs = null; }
            rh = null;
        }

        public void Dispose() { Close(); }
    }
}
