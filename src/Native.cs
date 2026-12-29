using System;
using System.Runtime.InteropServices;

static class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct BITMAPINFO { public int size, w, h; public short planes, bpp; public int compression, image, xppm, yppm, used, important, color; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int w, h; }
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int l, t, r, b; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLEND { public byte op, flags, alpha, format; }
    [StructLayout(LayoutKind.Sequential)] public struct MSG { public IntPtr hwnd; public uint message; public IntPtr w, l; public uint time; public POINT p; public uint extra; }
    [StructLayout(LayoutKind.Sequential)] public struct CURSORINFO { public int size, flags; public IntPtr cursor; public POINT p; }
    [StructLayout(LayoutKind.Sequential)] public struct RAWDEVICE { public ushort page, usage; public int flags; public IntPtr target; }
    [StructLayout(LayoutKind.Sequential)] public struct LASTINPUT { public int size; public uint time; }
    [StructLayout(LayoutKind.Sequential)] public struct GUITHREAD { public int size, flags; public IntPtr active, focus, capture, menuOwner, moveSize, caret; public RECT rc; }
    [StructLayout(LayoutKind.Sequential)] public struct ICONINFO { public bool icon; public int x, y; public IntPtr mask, color; }
    [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public IntPtr type; public int dx, dy, data, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO { public int size; public RECT all, work; public int flags; }

    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFO bi, uint usage, out IntPtr bits, IntPtr section, uint offset);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool GdiFlush();
    [DllImport("gdi32.dll")] public static extern IntPtr CreateBitmap(int w, int h, uint planes, uint bpp, byte[] bits);

    public const uint WDA_NONE = 0x00, WDA_EXCLUDEFROMCAPTURE = 0x11;

    [DllImport("user32.dll", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr screen, ref POINT at, ref SIZE size, IntPtr src, ref POINT from, int key, ref BLEND b, int flags);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool SetWindowDisplayAffinity(IntPtr h, uint affinity);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int how);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int ht, int flags);
    [DllImport("user32.dll")] public static extern bool PeekMessage(out MSG m, IntPtr h, uint a, uint b, uint remove);
    [DllImport("user32.dll")] public static extern bool TranslateMessage(ref MSG m);
    [DllImport("user32.dll")] public static extern IntPtr DispatchMessage(ref MSG m);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern bool GetCursorInfo(ref CURSORINFO c);
    [DllImport("user32.dll")] public static extern IntPtr LoadCursor(IntPtr inst, IntPtr name);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool SetSystemCursor(IntPtr cursor, uint id);
    [DllImport("user32.dll")] public static extern IntPtr CreateIconIndirect(ref ICONINFO i);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr i);
    [DllImport("user32.dll")] public static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int w, int h, int step, IntPtr brush, int flags);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool SystemParametersInfo(uint a, uint b, IntPtr c, uint d);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterRawInputDevices(RAWDEVICE[] d, int n, int size);
    [DllImport("user32.dll")] public static extern int GetRawInputData(IntPtr h, int cmd, byte[] data, ref int size, int header);
    [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUT l);
    [DllImport("user32.dll")] public static extern bool GetGUIThreadInfo(uint thread, ref GUITHREAD g);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern IntPtr OpenInputDesktop(int flags, bool inherit, uint access);
    [DllImport("user32.dll")] public static extern bool CloseDesktop(IntPtr d);
    [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] public static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
    [DllImport("advapi32.dll")] public static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);
    [DllImport("advapi32.dll")] public static extern bool GetTokenInformation(IntPtr token, int what, out int value, int size, out int used);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT p, int flags);
    [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO i);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr h, int id, int mods, int key);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll", SetLastError = true)] public static extern int SendInput(int n, MOUSEINPUT[] i, int size);
    [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr m, int type, out uint x, out uint y);
    [DllImport("dwmapi.dll")] public static extern int DwmFlush();
    [DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int state);
    [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint ms);

    public static double Scale(POINT p) => GetDpiForMonitor(MonitorFromPoint(p, 2), 0, out var x, out _) == 0 && x > 0 ? x / 96.0 : 1;
}

/// How much of the mouse Windows lets us hear right now.
enum Hearing { all, administrator, elsewhere }     // elsewhere: the permission, lock or sign-in screen
static class Reach
{
    static readonly bool weAreAdministrator = Administrator(Native.GetCurrentProcess()); static uint lastPid; static bool lastAnswer;
    public static Hearing Now()
    {
        var d = Native.OpenInputDesktop(0, false, 1); if (d == IntPtr.Zero) return Hearing.elsewhere; Native.CloseDesktop(d);
        if (weAreAdministrator) return Hearing.all;
        Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out uint pid); if (pid == 0) return Hearing.all;
        if (pid != lastPid)
        {
            var p = Native.OpenProcess(0x1000, false, pid); lastAnswer = p == IntPtr.Zero || Administrator(p); lastPid = pid;
            if (p != IntPtr.Zero) Native.CloseHandle(p);
        }
        return lastAnswer ? Hearing.administrator : Hearing.all;
    }
    /// Being refused an answer also means the program stands above us.
    static bool Administrator(IntPtr process)
    {
        if (!Native.OpenProcessToken(process, 8, out var t)) return true;
        try { return !Native.GetTokenInformation(t, 20, out int on, 4, out _) || on != 0; } finally { Native.CloseHandle(t); }
    }
}

/// Swaps Windows' arrow for a Rhodes star, a dot, or nothing. Text, hand and resize pointers carry meaning, so those stay as they are.
static class SystemPointer
{
    static readonly uint[] Ids = { 32512, 32650 };      // the arrow, and the arrow with a spinner
    public static readonly IntPtr Arrow = Native.LoadCursor(IntPtr.Zero, (IntPtr)32512), Starting = Native.LoadCursor(IntPtr.Zero, (IntPtr)32650), Wait = Native.LoadCursor(IntPtr.Zero, (IntPtr)32514);
    static readonly object gate = new object(); static bool changed;

    public static void Replace(bool dot, double scale) => Replace(dot ? "dot" : "none", scale);
    public static void Replace(string dotStyle, double scale)
    {
        lock (gate)
        {
            foreach (var id in Ids) { var c = Make(dotStyle, scale); if (c != IntPtr.Zero && !Native.SetSystemCursor(c, id)) Native.DestroyIcon(c); }    // Windows takes over the cursor it is given
            changed = true;
        }
    }
    public static void Restore(bool force = false) { lock (gate) { if (!changed && !force) return; Native.SystemParametersInfo(0x57, 0, IntPtr.Zero, 0); changed = false; } }   // reload the user's own set

    public static IntPtr Make(string dotStyle, double scale)
    {
        int n = Math.Max(32, Native.GetSystemMetrics(13));
        string mode = string.IsNullOrEmpty(dotStyle) ? "rhodes" : dotStyle;
        using (var s = new Surface(n, n))
        {
            s.Clear();
            if (mode == "dot")
            {
                using (var g = System.Drawing.Graphics.FromImage(s.bmp))
                {
                    float r = Math.Min(n / 2f - 2f, 4.5f * (float)scale), m = n / 2f;
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.FillEllipse(System.Drawing.Brushes.White, m - r, m - r, 2 * r, 2 * r);
                    float q = Math.Max(1.2f, r - 1.5f * (float)scale);
                    using (var b = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(64, 64, 64))) g.FillEllipse(b, m - q, m - q, 2 * q, 2 * q);
                }
            }
            else if (mode != "none")
            {
                // Rhodes Island cyan (#4FC4EE) 4-point diamond star with crisp white outer border + thin dark ink rim on hotspot (n/2, n/2).
                using (var g = System.Drawing.Graphics.FromImage(s.bmp))
                using (var path = new System.Drawing.Drawing2D.GraphicsPath())
                {
                    float k = (float)Math.Max(0.75, Math.Min(2.2, scale));
                    float m = n / 2f, R = Math.Min(m - 2.6f, 7.2f * k), rIn = R * 0.36f;
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                    var pts = new System.Drawing.PointF[8];
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4.0;
                        float rad = i % 2 == 0 ? R : rIn;
                        pts[i] = new System.Drawing.PointF(m + (float)Math.Cos(a) * rad, m + (float)Math.Sin(a) * rad);
                    }
                    path.AddPolygon(pts);
                    using (var outer = new System.Drawing.Pen(System.Drawing.Color.White, Math.Max(2.2f, 2.8f * k)) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round, StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
                        g.DrawPath(outer, path);
                    using (var rim = new System.Drawing.Pen(System.Drawing.Color.FromArgb(26, 27, 32), Math.Max(1.0f, 1.35f * k)) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round, StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
                        g.DrawPath(rim, path);
                    using (var cyan = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(0x4F, 0xC4, 0xEE)))
                        g.FillPath(cyan, path);
                    float cR = Math.Max(1.0f, 1.25f * k);
                    g.FillEllipse(System.Drawing.Brushes.White, m - cR, m - cR, 2 * cR, 2 * cR);
                }
            }
            Native.GdiFlush();
            var pixels = new byte[n * n * 4]; Marshal.Copy(s.bits, pixels, 0, pixels.Length);
            int row = (n + 15) / 16 * 2; var mask = new byte[row * n]; for (int i = 0; i < mask.Length; i++) mask[i] = 255;
            var info = new Native.ICONINFO { x = n / 2, y = n / 2, mask = Native.CreateBitmap(n, n, 1, 1, mask), color = Native.CreateBitmap(n, n, 1, 32, pixels) };
            var c = Native.CreateIconIndirect(ref info); Native.DeleteObject(info.mask); Native.DeleteObject(info.color); return c;
        }
    }
    /// What the arrow looks like right now, as a number. For the tests.
    public static unsafe long Fingerprint()
    {
        using (var s = new Surface(64, 64))
        {
            s.Clear(); Native.DrawIconEx(s.dc, 0, 0, Native.LoadCursor(IntPtr.Zero, (IntPtr)32512), 64, 64, 0, IntPtr.Zero, 3); Native.GdiFlush();
            long h = 17; var p = (uint*)s.bits; for (int i = 0; i < 64 * 64; i++) h = h * 31 + p[i]; return h;
        }
    }
}

/// Parses and formats Windows global hotkey strings (Ctrl/Alt/Shift/Win + A-Z / 0-9 / F1-F12).
static class HotkeyParser
{
    public const int MOD_ALT = 0x0001, MOD_CONTROL = 0x0002, MOD_SHIFT = 0x0004, MOD_WIN = 0x0008, MOD_NOREPEAT = 0x4000;
    public const string Default = "Ctrl+Alt+Shift+C";

    public static bool TryParse(string text, out int mods, out int vk, out string normalized)
    {
        mods = 0; vk = 0; normalized = "";
        if (string.IsNullOrWhiteSpace(text)) return false;
        var parts = text.Split('+');
        foreach (var raw in parts)
        {
            string tok = raw.Trim();
            if (tok.Length == 0) return false;
            string up = tok.ToUpperInvariant();
            if (up == "CTRL" || up == "CONTROL") { mods |= MOD_CONTROL; continue; }
            if (up == "ALT" || up == "MENU") { mods |= MOD_ALT; continue; }
            if (up == "SHIFT") { mods |= MOD_SHIFT; continue; }
            if (up == "WIN" || up == "WINDOWS" || up == "META" || up == "SUPER") { mods |= MOD_WIN; continue; }
            if (vk != 0) return false; // only one main key allowed
            if (up.Length == 1 && ((up[0] >= 'A' && up[0] <= 'Z') || (up[0] >= '0' && up[0] <= '9'))) { vk = up[0]; continue; }
            if (up.Length == 2 && up[0] == 'D' && up[1] >= '0' && up[1] <= '9') { vk = up[1]; continue; }
            if (up.Length >= 2 && up[0] == 'F' && int.TryParse(up.Substring(1), out int fn) && fn >= 1 && fn <= 12) { vk = 0x70 + (fn - 1); continue; }
            return false;
        }
        if (mods == 0 || vk == 0) return false;
        normalized = Format(mods, vk);
        return normalized.Length > 0;
    }

    public static string Format(int mods, int vk)
    {
        int m = mods & 0x0F;
        if (m == 0) return "";
        string key = vk >= 'A' && vk <= 'Z' ? ((char)vk).ToString() : vk >= '0' && vk <= '9' ? ((char)vk).ToString() : vk >= 0x70 && vk <= 0x7B ? "F" + (vk - 0x70 + 1) : null;
        if (key == null) return "";
        var list = new System.Collections.Generic.List<string>(5);
        if ((m & MOD_CONTROL) != 0) list.Add("Ctrl");
        if ((m & MOD_ALT) != 0) list.Add("Alt");
        if ((m & MOD_SHIFT) != 0) list.Add("Shift");
        if ((m & MOD_WIN) != 0) list.Add("Win");
        list.Add(key);
        return string.Join("+", list);
    }
}

static class SystemVolume
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnumerator { [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr list); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDevice d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr n); [PreserveSig] int UnregisterControlChangeNotify(IntPtr n); [PreserveSig] int GetChannelCount(out int n);
        [PreserveSig] int SetMasterVolumeLevel(float db, IntPtr ctx); [PreserveSig] int SetMasterVolumeLevelScalar(float v, IntPtr ctx); [PreserveSig] int GetMasterVolumeLevel(out float db); [PreserveSig] int GetMasterVolumeLevelScalar(out float v);
        [PreserveSig] int SetChannelVolumeLevel(int c, float db, IntPtr ctx); [PreserveSig] int SetChannelVolumeLevelScalar(int c, float v, IntPtr ctx); [PreserveSig] int GetChannelVolumeLevel(int c, out float db); [PreserveSig] int GetChannelVolumeLevelScalar(int c, out float v);
        [PreserveSig] int SetMute(bool m, IntPtr ctx); [PreserveSig] int GetMute(out bool m);
    }
    static IEnumerator all;
    public static float? Read()
    {
        try
        {
            all = all ?? (IEnumerator)new Enumerator();
            if (all.GetDefaultAudioEndpoint(0, 1, out var d) != 0) return null;      // no speakers
            var iid = typeof(IVolume).GUID; int hr = d.Activate(ref iid, 23, IntPtr.Zero, out var o); Marshal.ReleaseComObject(d);
            if (hr != 0) return null;
            var v = (IVolume)o; v.GetMute(out var mute); v.GetMasterVolumeLevelScalar(out var x); Marshal.ReleaseComObject(o); return mute ? 0 : x;
        }
        catch (COMException) { all = null; return null; }
    }
}
