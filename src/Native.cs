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
    [StructLayout(LayoutKind.Sequential)] public struct POWERSTATUS { public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag; public int BatteryLifeTime, BatteryFullLifeTime; }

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
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern bool QueryFullProcessImageName(IntPtr hProcess, int flags, System.Text.StringBuilder exeName, ref int size);
    [DllImport("kernel32.dll")] public static extern bool GetSystemPowerStatus(out POWERSTATUS s);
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
    public static bool IsOnBattery() => GetSystemPowerStatus(out var s) && s.ACLineStatus == 0;
}

/// Semantic category of the active Windows system cursor.
enum CursorKind { normal, hand, text, busy, resize, no, cross, help, custom }

/// How much of the mouse Windows lets us hear right now.
enum Hearing { all, administrator, elsewhere }     // elsewhere: the permission, lock or sign-in screen
static class Reach
{
    static readonly bool weAreAdministrator = Administrator(Native.GetCurrentProcess());
    static uint lastPid, lastNamePid; static bool lastAnswer; static string lastProcName = "";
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
    /// Lowercase process name (without .exe) of the active foreground window, cached per PID.
    public static string ForegroundProcessName()
    {
        var h = Native.GetForegroundWindow(); if (h == IntPtr.Zero) return "";
        Native.GetWindowThreadProcessId(h, out uint pid); if (pid == 0) return "";
        if (pid == lastNamePid) return lastProcName;
        lastNamePid = pid; lastProcName = "";
        var p = Native.OpenProcess(0x1000, false, pid);
        if (p != IntPtr.Zero)
        {
            try
            {
                var sb = new System.Text.StringBuilder(512); int len = sb.Capacity;
                if (Native.QueryFullProcessImageName(p, 0, sb, ref len) && len > 0)
                    lastProcName = System.IO.Path.GetFileNameWithoutExtension(sb.ToString(0, len)).ToLowerInvariant();
            }
            finally { Native.CloseHandle(p); }
        }
        return lastProcName;
    }
    /// Being refused an answer also means the program stands above us.
    static bool Administrator(IntPtr process)
    {
        if (!Native.OpenProcessToken(process, 8, out var t)) return true;
        try { return !Native.GetTokenInformation(t, 20, out int on, 4, out _) || on != 0; } finally { Native.CloseHandle(t); }
    }
}

/// Replaces Windows system cursor slots (either arrow-only or all 15 OCR_* slots) with Rhodes Island themed vector cursors.
static class SystemPointer
{
    public static readonly uint[] AllIds = { 32512, 32513, 32514, 32515, 32516, 32631, 32642, 32643, 32644, 32645, 32646, 32648, 32649, 32650, 32651 };
    static readonly uint[] ArrowIds = { 32512, 32650 };
    public static readonly IntPtr Arrow = Native.LoadCursor(IntPtr.Zero, (IntPtr)32512), Starting = Native.LoadCursor(IntPtr.Zero, (IntPtr)32650), Wait = Native.LoadCursor(IntPtr.Zero, (IntPtr)32514);
    static readonly System.Collections.Generic.Dictionary<uint, IntPtr> IdHandles = new System.Collections.Generic.Dictionary<uint, IntPtr>();
    static readonly System.Collections.Generic.Dictionary<IntPtr, CursorKind> HandleKinds = new System.Collections.Generic.Dictionary<IntPtr, CursorKind>();
    static readonly object gate = new object(); static bool changed, usedAllSlots;

    static SystemPointer()
    {
        foreach (var id in AllIds)
        {
            var h = Native.LoadCursor(IntPtr.Zero, (IntPtr)id);
            IdHandles[id] = h;
            if (h != IntPtr.Zero) HandleKinds[h] = KindForId(id);
        }
    }

    static CursorKind KindForId(uint id)
    {
        switch (id)
        {
            case 32649: return CursorKind.hand;
            case 32513: return CursorKind.text;
            case 32514: case 32650: return CursorKind.busy;
            case 32642: case 32643: case 32644: case 32645: case 32646: return CursorKind.resize;
            case 32648: return CursorKind.no;
            case 32515: return CursorKind.cross;
            case 32651: return CursorKind.help;
            default: return CursorKind.normal;
        }
    }

    public static IntPtr HandleFor(uint id) => IdHandles.TryGetValue(id, out var h) ? h : IntPtr.Zero;
    public static CursorKind Classify(IntPtr hCursor) => hCursor == IntPtr.Zero ? CursorKind.normal : HandleKinds.TryGetValue(hCursor, out var k) ? k : CursorKind.custom;

    public static void Replace(bool dot, double scale) => Replace("arrowOnly", dot ? "dot" : "none", scale);
    public static void Replace(string dotStyle, double scale) => Replace("arrowOnly", dotStyle, scale);
    public static void Replace(string takeoverMode, string dotStyle, double scale)
    {
        lock (gate)
        {
            string mode = takeoverMode == "allMinimal" || takeoverMode == "arrowOnly" ? takeoverMode : "allTheme";
            bool full = mode != "arrowOnly";
            if (!full && usedAllSlots)
            {
                Native.SystemParametersInfo(0x57, 0, IntPtr.Zero, 0);
                usedAllSlots = false;
            }
            var ids = full ? AllIds : ArrowIds;
            foreach (var id in ids)
            {
                var c = MakeFor(id, mode, dotStyle, scale);
                if (c != IntPtr.Zero && !Native.SetSystemCursor(c, id)) Native.DestroyIcon(c);
            }
            changed = true;
            usedAllSlots = full;
        }
    }
    public static void Restore(bool force = false) { lock (gate) { if (!changed && !force) return; Native.SystemParametersInfo(0x57, 0, IntPtr.Zero, 0); changed = false; usedAllSlots = false; } }

    public static IntPtr Make(string dotStyle, double scale) => MakeFor(32512, "allTheme", dotStyle, scale);

    public static IntPtr MakeFor(uint id, string takeoverMode, string dotStyle, double scale)
    {
        int n = Math.Max(32, Native.GetSystemMetrics(13));
        string mode = takeoverMode == "allMinimal" || takeoverMode == "arrowOnly" ? takeoverMode : "allTheme";
        string dot = string.IsNullOrEmpty(dotStyle) ? "rhodes" : dotStyle;
        float k = (float)Math.Max(0.75, Math.Min(2.2, scale)), m = n / 2f;
        int hx = n / 2, hy = n / 2;

        using (var s = new Surface(n, n))
        {
            s.Clear();
            using (var g = System.Drawing.Graphics.FromImage(s.bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                if (mode == "allMinimal" || id == 32512)
                {
                    DrawBaseMarker(g, n, m, k, dot);
                }
                else
                {
                    switch (id)
                    {
                        case 32650: // APPSTARTING: base marker + mini cyan loading ring accent
                            DrawBaseMarker(g, n, m, k, dot);
                            DrawMiniSpinner(g, n, m, k, dot == "none" ? 5.2f : 8.6f);
                            break;
                        case 32516: // UP: upward-pointing Rhodes cyan star arrow
                            DrawUpStar(g, n, m, k);
                            break;
                        case 32649: // HAND: crisp Rhodes cyan fingertip pointer (hotspot at fingertip)
                            DrawHandPointer(g, n, m, k, out hx, out hy);
                            break;
                        case 32513: // IBEAM: slender Rhodes cyan I-beam with delicate serifs
                            DrawIBeam(g, n, m, k);
                            break;
                        case 32515: // CROSS: precision crosshair with open center gap
                            DrawCrosshair(g, n, m, k);
                            break;
                        case 32514: // WAIT: gold + cyan Originite diamond wait ring
                            DrawWaitDiamond(g, n, m, k);
                            break;
                        case 32642: DrawResizeArrow(g, n, m, k, 45f); break;   // SIZENWSE
                        case 32643: DrawResizeArrow(g, n, m, k, -45f); break;  // SIZENESW
                        case 32644: DrawResizeArrow(g, n, m, k, 0f); break;    // SIZEWE
                        case 32645: DrawResizeArrow(g, n, m, k, 90f); break;   // SIZENS
                        case 32646: DrawMoveArrows(g, n, m, k); break;         // SIZEALL
                        case 32648: DrawForbidden(g, n, m, k); break;          // NO
                        case 32651: DrawHelpStar(g, n, m, k); break;           // HELP
                        case 32631: DrawPenNib(g, n, m, k, out hx, out hy); break; // PEN
                        default: DrawBaseMarker(g, n, m, k, dot); break;
                    }
                }
            }
            Native.GdiFlush();
            var pixels = new byte[n * n * 4]; Marshal.Copy(s.bits, pixels, 0, pixels.Length);
            int row = (n + 15) / 16 * 2; var mask = new byte[row * n]; for (int i = 0; i < mask.Length; i++) mask[i] = 255;
            var info = new Native.ICONINFO { x = Math.Clamp(hx, 0, n - 1), y = Math.Clamp(hy, 0, n - 1), mask = Native.CreateBitmap(n, n, 1, 1, mask), color = Native.CreateBitmap(n, n, 1, 32, pixels) };
            var c = Native.CreateIconIndirect(ref info); Native.DeleteObject(info.mask); Native.DeleteObject(info.color); return c;
        }
    }

    static readonly System.Drawing.Color RhodesCyan = System.Drawing.Color.FromArgb(0x4F, 0xC4, 0xEE);
    static readonly System.Drawing.Color RhodesInk = System.Drawing.Color.FromArgb(0x1A, 0x1B, 0x20);
    static readonly System.Drawing.Color RhodesGold = System.Drawing.Color.FromArgb(0xFF, 0xBA, 0x3B);
    static readonly System.Drawing.Color RhodesRed = System.Drawing.Color.FromArgb(0xE8, 0x4A, 0x5F);

    static System.Drawing.Pen RoundPen(System.Drawing.Color c, float w) =>
        new System.Drawing.Pen(c, w) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round, StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };

    static void FillOutlined(System.Drawing.Graphics g, System.Drawing.Drawing2D.GraphicsPath path, System.Drawing.Color fill, float k)
    {
        using (var outer = RoundPen(System.Drawing.Color.White, Math.Max(2.2f, 2.8f * k))) g.DrawPath(outer, path);
        using (var rim = RoundPen(RhodesInk, Math.Max(1.0f, 1.35f * k))) g.DrawPath(rim, path);
        using (var br = new System.Drawing.SolidBrush(fill)) g.FillPath(br, path);
    }

    static void StrokeOutlined(System.Drawing.Graphics g, System.Drawing.Drawing2D.GraphicsPath path, System.Drawing.Color stroke, float w, float k)
    {
        using (var outer = RoundPen(System.Drawing.Color.White, w + Math.Max(2.4f, 2.8f * k))) g.DrawPath(outer, path);
        using (var rim = RoundPen(RhodesInk, w + Math.Max(1.0f, 1.25f * k))) g.DrawPath(rim, path);
        using (var main = RoundPen(stroke, w)) g.DrawPath(main, path);
    }

    static void DrawBaseMarker(System.Drawing.Graphics g, int n, float m, float k, string dot)
    {
        if (dot == "none") return;
        if (dot == "dot")
        {
            float r = Math.Min(m - 2f, 4.5f * k);
            g.FillEllipse(System.Drawing.Brushes.White, m - r, m - r, 2 * r, 2 * r);
            float q = Math.Max(1.2f, r - 1.5f * k);
            using (var b = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(64, 64, 64))) g.FillEllipse(b, m - q, m - q, 2 * q, 2 * q);
            return;
        }
        using (var path = new System.Drawing.Drawing2D.GraphicsPath())
        {
            float R = Math.Min(m - 2.6f, 7.2f * k), rIn = R * 0.36f;
            var pts = new System.Drawing.PointF[8];
            for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4.0; float rad = i % 2 == 0 ? R : rIn; pts[i] = new System.Drawing.PointF(m + (float)Math.Cos(a) * rad, m + (float)Math.Sin(a) * rad); }
            path.AddPolygon(pts);
            FillOutlined(g, path, RhodesCyan, k);
            float cR = Math.Max(1.0f, 1.25f * k);
            g.FillEllipse(System.Drawing.Brushes.White, m - cR, m - cR, 2 * cR, 2 * cR);
        }
    }

    static void DrawMiniSpinner(System.Drawing.Graphics g, int n, float m, float k, float baseRad)
    {
        float r = Math.Min(m - 2.4f, baseRad * k);
        using (var p1 = new System.Drawing.Drawing2D.GraphicsPath())
        using (var p2 = new System.Drawing.Drawing2D.GraphicsPath())
        {
            p1.AddArc(m - r, m - r, 2 * r, 2 * r, -55, 130);
            p2.AddArc(m - r, m - r, 2 * r, 2 * r, 125, 130);
            StrokeOutlined(g, p1, RhodesCyan, Math.Max(1.5f, 1.7f * k), k * 0.8f);
            StrokeOutlined(g, p2, RhodesGold, Math.Max(1.5f, 1.7f * k), k * 0.8f);
        }
    }

    static void DrawUpStar(System.Drawing.Graphics g, int n, float m, float k)
    {
        float r = Math.Min(m - 2.8f, 8.8f * k);
        using (var p = new System.Drawing.Drawing2D.GraphicsPath())
        {
            p.AddPolygon(new[] {
                new System.Drawing.PointF(m, m - r),
                new System.Drawing.PointF(m + r * 0.56f, m + r * 0.25f),
                new System.Drawing.PointF(m + r * 0.20f, m + r * 0.14f),
                new System.Drawing.PointF(m + r * 0.20f, m + r * 0.82f),
                new System.Drawing.PointF(m - r * 0.20f, m + r * 0.82f),
                new System.Drawing.PointF(m - r * 0.20f, m + r * 0.14f),
                new System.Drawing.PointF(m - r * 0.56f, m + r * 0.25f),
            });
            FillOutlined(g, p, RhodesCyan, k);
            float cR = Math.Max(0.9f, 1.1f * k);
            g.FillEllipse(System.Drawing.Brushes.White, m - cR, m - cR, 2 * cR, 2 * cR);
        }
    }

    static void DrawHandPointer(System.Drawing.Graphics g, int n, float m, float k, out int hx, out int hy)
    {
        float s = Math.Min((n - 6f) / 18f, k);
        float tx = Math.Max(3f, m - 4.5f * s), ty = Math.Max(3f, m - 7.5f * s);
        hx = (int)Math.Round(tx); hy = (int)Math.Round(ty);
        using (var p = new System.Drawing.Drawing2D.GraphicsPath())
        {
            // Sleek Rhodes diamond-tipped pointer arrow (fingertip precision at (tx, ty))
            p.AddPolygon(new[] {
                new System.Drawing.PointF(tx, ty),
                new System.Drawing.PointF(tx + 10.6f * s, ty + 7.2f * s),
                new System.Drawing.PointF(tx + 6.0f * s, ty + 8.4f * s),
                new System.Drawing.PointF(tx + 8.4f * s, ty + 13.6f * s),
                new System.Drawing.PointF(tx + 5.8f * s, ty + 14.8f * s),
                new System.Drawing.PointF(tx + 3.4f * s, ty + 9.6f * s),
                new System.Drawing.PointF(tx + 0.4f * s, ty + 13.2f * s),
            });
            FillOutlined(g, p, RhodesCyan, s);
            float dR = Math.Max(1.0f, 1.3f * s);
            g.FillEllipse(System.Drawing.Brushes.White, tx + 3.2f * s - dR, ty + 5.8f * s - dR, 2 * dR, 2 * dR);
        }
    }

    static void DrawIBeam(System.Drawing.Graphics g, int n, float m, float k)
    {
        float h = Math.Min(m - 3.2f, 9.2f * k), w = Math.Min(m - 3.5f, 3.8f * k);
        using (var p = new System.Drawing.Drawing2D.GraphicsPath())
        {
            p.AddLine(m, m - h, m, m + h);
            p.StartFigure(); p.AddLine(m - w, m - h, m + w, m - h);
            p.StartFigure(); p.AddLine(m - w, m + h, m + w, m + h);
            StrokeOutlined(g, p, RhodesCyan, Math.Max(1.5f, 1.8f * k), k * 0.9f);
        }
    }

    static void DrawCrosshair(System.Drawing.Graphics g, int n, float m, float k)
    {
        float r1 = Math.Min(m - 2.8f, 9.5f * k), r0 = Math.Max(2.4f, 3.0f * k);
        using (var p = new System.Drawing.Drawing2D.GraphicsPath())
        {
            p.AddLine(m - r1, m, m - r0, m);
            p.StartFigure(); p.AddLine(m + r0, m, m + r1, m);
            p.StartFigure(); p.AddLine(m, m - r1, m, m - r0);
            p.StartFigure(); p.AddLine(m, m + r0, m, m + r1);
            StrokeOutlined(g, p, RhodesCyan, Math.Max(1.5f, 1.8f * k), k * 0.85f);
        }
    }

    static void DrawWaitDiamond(System.Drawing.Graphics g, int n, float m, float k)
    {
        float r = Math.Min(m - 3.2f, 7.6f * k);
        using (var pGold = new System.Drawing.Drawing2D.GraphicsPath())
        using (var pCyan = new System.Drawing.Drawing2D.GraphicsPath())
        {
            pGold.AddLines(new[] { new System.Drawing.PointF(m, m - r), new System.Drawing.PointF(m + r, m), new System.Drawing.PointF(m + r * 0.25f, m + r * 0.75f) });
            pCyan.AddLines(new[] { new System.Drawing.PointF(m, m + r), new System.Drawing.PointF(m - r, m), new System.Drawing.PointF(m - r * 0.25f, m - r * 0.75f) });
            StrokeOutlined(g, pGold, RhodesGold, Math.Max(2.0f, 2.3f * k), k * 0.9f);
            StrokeOutlined(g, pCyan, RhodesCyan, Math.Max(2.0f, 2.3f * k), k * 0.9f);
            float cR = Math.Max(1.3f, 1.6f * k);
            g.FillEllipse(System.Drawing.Brushes.White, m - cR, m - cR, 2 * cR, 2 * cR);
        }
    }

    static void DrawResizeArrow(System.Drawing.Graphics g, int n, float m, float k, float deg)
    {
        float r = Math.Min(m - 3.0f, 9.6f * k), head = r * 0.42f, shaft = Math.Max(1.3f, 1.5f * k);
        var st = g.Save();
        g.TranslateTransform(m, m); g.RotateTransform(deg);
        using (var p = new System.Drawing.Drawing2D.GraphicsPath())
        {
            p.AddPolygon(new[] {
                new System.Drawing.PointF(-r, 0),
                new System.Drawing.PointF(-r + head, -head * 0.85f),
                new System.Drawing.PointF(-r + head, -shaft),
                new System.Drawing.PointF(r - head, -shaft),
                new System.Drawing.PointF(r - head, -head * 0.85f),
                new System.Drawing.PointF(r, 0),
                new System.Drawing.PointF(r - head, head * 0.85f),
                new System.Drawing.PointF(r - head, shaft),
                new System.Drawing.PointF(-r + head, shaft),
                new System.Drawing.PointF(-r + head, head * 0.85f),
            });
            FillOutlined(g, p, RhodesCyan, k * 0.9f);
        }
        g.Restore(st);
    }

    static void DrawMoveArrows(System.Drawing.Graphics g, int n, float m, float k)
    {
        float r = Math.Min(m - 2.8f, 9.8f * k), h = r * 0.36f, s = Math.Max(1.2f, 1.35f * k);
        using (var p = new System.Drawing.Drawing2D.GraphicsPath())
        {
            p.AddPolygon(new[] {
                new System.Drawing.PointF(m, m - r), new System.Drawing.PointF(m + h, m - r + h), new System.Drawing.PointF(m + s, m - r + h),
                new System.Drawing.PointF(m + s, m - s),
                new System.Drawing.PointF(m + r - h, m - s), new System.Drawing.PointF(m + r - h, m - h), new System.Drawing.PointF(m + r, m),
                new System.Drawing.PointF(m + r - h, m + h), new System.Drawing.PointF(m + r - h, m + s),
                new System.Drawing.PointF(m + s, m + s),
                new System.Drawing.PointF(m + s, m + r - h), new System.Drawing.PointF(m + h, m + r - h), new System.Drawing.PointF(m, m + r),
                new System.Drawing.PointF(m - h, m + r - h), new System.Drawing.PointF(m - s, m + r - h),
                new System.Drawing.PointF(m - s, m + s),
                new System.Drawing.PointF(m - r + h, m + s), new System.Drawing.PointF(m - r + h, m + h), new System.Drawing.PointF(m - r, m),
                new System.Drawing.PointF(m - r + h, m - h), new System.Drawing.PointF(m - r + h, m - s),
                new System.Drawing.PointF(m - s, m - s),
                new System.Drawing.PointF(m - s, m - r + h), new System.Drawing.PointF(m - h, m - r + h),
            });
            FillOutlined(g, p, RhodesCyan, k * 0.85f);
            float cR = Math.Max(1.0f, 1.2f * k);
            g.FillEllipse(System.Drawing.Brushes.White, m - cR, m - cR, 2 * cR, 2 * cR);
        }
    }

    static void DrawForbidden(System.Drawing.Graphics g, int n, float m, float k)
    {
        float r = Math.Min(m - 3.2f, 7.8f * k), d = r * 0.707f;
        using (var p = new System.Drawing.Drawing2D.GraphicsPath())
        {
            p.AddEllipse(m - r, m - r, 2 * r, 2 * r);
            p.StartFigure(); p.AddLine(m - d, m - d, m + d, m + d);
            StrokeOutlined(g, p, RhodesRed, Math.Max(2.0f, 2.3f * k), k * 0.9f);
        }
    }

    static void DrawHelpStar(System.Drawing.Graphics g, int n, float m, float k)
    {
        DrawBaseMarker(g, n, m, k * 0.88f, "rhodes");
        float qs = Math.Min(k, (n - 10f) / 20f);
        float qx = Math.Min(n - 3.6f * qs - 2f, m + 5.8f * qs), qy = Math.Min(n - 4.8f * qs - 2f, m + 4.0f * qs);
        using (var p = new System.Drawing.Drawing2D.GraphicsPath())
        {
            p.AddArc(qx - 2.3f * qs, qy - 3.2f * qs, 4.6f * qs, 3.8f * qs, 180, 250);
            p.AddLine(qx, qy + 0.5f * qs, qx, qy + 1.8f * qs);
            StrokeOutlined(g, p, RhodesCyan, Math.Max(1.3f, 1.5f * qs), qs * 0.75f);
        }
        float dr = Math.Max(0.95f, 1.1f * qs);
        g.FillEllipse(System.Drawing.Brushes.White, qx - dr * 1.6f, qy + 3.4f * qs - dr * 1.6f, dr * 3.2f, dr * 3.2f);
        using (var br = new System.Drawing.SolidBrush(RhodesCyan)) g.FillEllipse(br, qx - dr, qy + 3.4f * qs - dr, dr * 2, dr * 2);
    }

    static void DrawPenNib(System.Drawing.Graphics g, int n, float m, float k, out int hx, out int hy)
    {
        float s = Math.Min((n - 6f) / 18f, k);
        float tx = Math.Max(3f, m - 6.5f * s), ty = Math.Min(n - 3f, m + 6.5f * s);
        hx = (int)Math.Round(tx); hy = (int)Math.Round(ty);
        using (var p = new System.Drawing.Drawing2D.GraphicsPath())
        {
            p.AddPolygon(new[] {
                new System.Drawing.PointF(tx, ty),
                new System.Drawing.PointF(tx + 3.2f * s, ty - 7.8f * s),
                new System.Drawing.PointF(tx + 10.8f * s, ty - 14.0f * s),
                new System.Drawing.PointF(tx + 14.0f * s, ty - 10.8f * s),
                new System.Drawing.PointF(tx + 7.8f * s, ty - 3.2f * s),
            });
            FillOutlined(g, p, RhodesCyan, s);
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
