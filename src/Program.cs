using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Threading;

static class Program
{
    public static readonly string Exe = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule.FileName;
    const string Id = @"Local\AmiyaCatCursor.App";
    static Tray tray;

    [DllImport("kernel32.dll")] static extern bool AttachConsole(int pid);

    [STAThread]
    static int Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        string After(string flag) { int i = Array.IndexOf(args, flag); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        if (After("--guard") is string pid) return Guard(int.Parse(pid));
        bool testing = args.Any(a => a.EndsWith("test") || a == "--sheet" || a == "--icon");
        try
        {
            if (After("--sheet") is string sheet) { Still.Sheet(sheet); Toys.Sheet(Path.ChangeExtension(sheet, null) + "-toys.png"); return 0; }
            if (After("--icon") is string icon) { Still.Ico(Style.Builtins[0], icon); return 0; }
            if (After("--logictest") is string log) return SelfTest.Logic(log) ? 0 : 1;
            if (After("--screentest") is string shots) return SelfTest.Screen(shots) ? 0 : 1;
            if (After("--studiotest") is string win) return SelfTest.StudioTest(win) ? 0 : 1;
            return Run(args);
        }
        catch (Exception e)
        {
            SystemPointer.Restore();
            if (testing) { File.AppendAllText(Path.Combine(Path.GetTempPath(), "catcursor-error.txt"), e + "\n"); return 3; }
            Oops(e); return 2;
        }
    }

    static int Run(string[] args)
    {
        using (var one = new Mutex(true, Id, out bool first)) using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, Id + ".Show"))
        {
            if (!first) { show.Set(); return 0; }       // already running: just open its window
            AppDomain.CurrentDomain.UnhandledException += (o, e) => SystemPointer.Restore(true);
            AppDomain.CurrentDomain.ProcessExit += (o, e) => SystemPointer.Restore();
            Process.Start(new ProcessStartInfo(Exe, "--guard " + Process.GetCurrentProcess().Id) { UseShellExecute = false });
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            var app = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown };
            var model = new Model(); var overlay = new Overlay(model); tray = new Tray(model, overlay, app);
            model.Toggled += () => { if (model.set.enabled) overlay.Start(); else overlay.Stop(); };
            if (model.set.enabled) overlay.Start();
            if (!args.Contains("--background")) tray.OpenStudio();
            app.SessionEnding += (o, e) => { overlay.Stop(); model.Save(); };
            var wait = ThreadPool.RegisterWaitForSingleObject(show, (o, t) => app.Dispatcher.BeginInvoke(new Action(tray.OpenStudio)), null, -1, false);
            app.Run();
            wait.Unregister(null); overlay.Stop(); model.Save(); tray.Dispose(); return 0;
        }
    }

    /// A second, sleeping copy of the app that gives the arrow back if the first one is killed.
    static int Guard(int pid)
    {
        try { using (var p = Process.GetProcessById(pid)) p.WaitForExit(); } catch (ArgumentException) { }
        Thread.Sleep(150);
        if (!Mutex.TryOpenExisting(Id, out var again)) SystemPointer.Restore(true); else again.Dispose();     // unless it was started anew
        return 0;
    }

    static int told;
    public static void Oops(Exception e)
    {
        try { File.AppendAllText(Path.Combine(Store.Folder, "errors.txt"), DateTime.Now + " " + e + "\n\n"); } catch (IOException) { }
        if (Interlocked.Exchange(ref told, 1) == 0 && Environment.GetEnvironmentVariable("CATCURSOR_DIR") == null)
            MessageBox.Show(Lang.L("error.stopped", "reason", e.Message) + "\n\n" + Lang.L("error.details", "file", Path.Combine(Store.Folder, "errors.txt")), "Amiya Cursor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}

/// The icon in the corner of the taskbar, its menu, and the shortcut.
sealed class Tray : NativeWindow, IDisposable
{
    readonly Model model; readonly Overlay overlay; readonly System.Windows.Application app; readonly NotifyIcon icon;
    readonly Dictionary<string, Bitmap> menuThumbs = new Dictionary<string, Bitmap>();
    readonly Dictionary<TossKind, Bitmap> tossIcons = new Dictionary<TossKind, Bitmap>();
    Studio studio; string drawn; IntPtr handle;
    string activeHotkey = HotkeyParser.Default; int activeMods, activeVk; bool hotkeyRegistered;

    public Tray(Model m, Overlay o, System.Windows.Application a)
    {
        model = m; overlay = o; app = a; CreateHandle(new CreateParams());
        icon = new NotifyIcon { Text = "Amiya Cursor", ContextMenuStrip = new ContextMenuStrip { ImageScalingSize = new Size(28, 28) } };
        icon.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) OpenStudio(); };
        icon.ContextMenuStrip.Opening += (s, e) => { Fill(icon.ContextMenuStrip.Items); e.Cancel = false; };
        RegisterHotkey(notifyFail: false);
        Fill(icon.ContextMenuStrip.Items); Draw(); icon.Visible = true;
        model.Changed += Draw; model.HotkeyChanged += OnHotkeyChanged;
    }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x312) model.Toggle(!model.set.enabled); base.WndProc(ref m); }

    void OnHotkeyChanged()
    {
        if (app.Dispatcher.CheckAccess()) RegisterHotkey(notifyFail: true);
        else app.Dispatcher.BeginInvoke(new Action(() => RegisterHotkey(notifyFail: true)));
    }

    void RegisterHotkey(bool notifyFail)
    {
        if (!HotkeyParser.TryParse(model.set.hotkey, out int mods, out int vk, out string norm))
            HotkeyParser.TryParse(HotkeyParser.Default, out mods, out vk, out norm);
        if (hotkeyRegistered && mods == activeMods && vk == activeVk)
        {
            activeHotkey = norm;
            return;
        }
        int prevMods = activeMods, prevVk = activeVk; string prevHotkey = activeHotkey; bool hadPrev = hotkeyRegistered;
        if (hotkeyRegistered) { Native.UnregisterHotKey(Handle, 1); hotkeyRegistered = false; }

        if (Native.RegisterHotKey(Handle, 1, mods | HotkeyParser.MOD_NOREPEAT, vk))
        {
            activeMods = mods; activeVk = vk; activeHotkey = norm; hotkeyRegistered = true;
            if (model.set.hotkey != norm) { model.set.hotkey = norm; model.SaveSoon(); }
            return;
        }

        // Fall back cleanly if Windows rejects the requested combination.
        if (hadPrev && Native.RegisterHotKey(Handle, 1, prevMods | HotkeyParser.MOD_NOREPEAT, prevVk))
        {
            activeMods = prevMods; activeVk = prevVk; activeHotkey = prevHotkey; hotkeyRegistered = true;
            if (model.set.hotkey != prevHotkey) { model.set.hotkey = prevHotkey; model.SaveSoon(); }
        }
        else if (HotkeyParser.TryParse(HotkeyParser.Default, out int dm, out int dvk, out string dnorm) && Native.RegisterHotKey(Handle, 1, dm | HotkeyParser.MOD_NOREPEAT, dvk))
        {
            activeMods = dm; activeVk = dvk; activeHotkey = dnorm; hotkeyRegistered = true;
            if (model.set.hotkey != dnorm) { model.set.hotkey = dnorm; model.SaveSoon(); }
        }
        if (notifyFail && icon != null)
            icon.ShowBalloonTip(2800, "Amiya Cursor", Lang.L("cursor.hotkeyFailed", "keys", norm), ToolTipIcon.Warning);
    }

    Bitmap ThumbFor(Style s)
    {
        string key = s.Key;
        if (menuThumbs.TryGetValue(key, out var hit)) return hit;
        return menuThumbs[key] = Studio.ThumbPicture(s, 56);
    }

    Bitmap TossIcon(TossKind kind)
    {
        if (tossIcons.TryGetValue(kind, out var hit)) return hit;
        Plaything p;
        switch (kind)
        {
            case TossKind.carrot: p = Plaything.carrot; break;
            case TossKind.originium: p = Plaything.originium; break;
            case TossKind.orundum: p = Plaything.orundum; break;
            case TossKind.sanity: p = Plaything.sanity; break;
            case TossKind.mouse: p = Plaything.mouse; break;
            case TossKind.feather: p = Plaything.feather; break;
            case TossKind.fish: p = Plaything.fish; break;
            default: p = Plaything.yarn; break;
        }
        return tossIcons[kind] = Toys.Picture(p, 56);
    }

    /// The icon follows the chosen style.
    void Draw()
    {
        var s = model.Current; if (drawn == s.Key) return; drawn = s.Key;
        using (var b = Still.Head(s, Math.Max(16, SystemInformation.SmallIconSize.Width))) { var h = b.GetHicon(); icon.Icon = Icon.FromHandle(h); if (handle != IntPtr.Zero) Native.DestroyIcon(handle); handle = h; }
    }
    void Fill(ToolStripItemCollection l)
    {
        void Add(string t, Action a, bool on = false, string keys = null, bool ok = true) => l.Add(new ToolStripMenuItem(t, null, (s, e) => a()) { Checked = on, ShortcutKeyDisplayString = keys, Enabled = ok });
        l.Clear();
        var all = model.All.ToList();
        var alive = new HashSet<string>(all.Select(x => x.Key));
        foreach (var stale in menuThumbs.Keys.Where(k => !alive.Contains(k)).ToArray()) { menuThumbs[stale].Dispose(); menuThumbs.Remove(stale); }

        Add(Lang.L(model.set.enabled ? "menu.off" : "menu.on"), () => model.Toggle(!model.set.enabled), false, activeHotkey); l.Add(new ToolStripSeparator());
        var styles = new ToolStripMenuItem(Lang.L("menu.style")); ((ToolStripDropDownMenu)styles.DropDown).ImageScalingSize = new Size(28, 28);
        foreach (var s in all) { string id = s.id; styles.DropDownItems.Add(new ToolStripMenuItem(s.Title.Replace("&", "&&"), ThumbFor(s), (o, e) => model.Select(id)) { Checked = id == model.Current.id }); }
        l.Add(styles);

        var toss = new ToolStripMenuItem(Lang.L("menu.toss")) { Enabled = model.set.enabled };
        ((ToolStripDropDownMenu)toss.DropDown).ImageScalingSize = new Size(24, 24);
        void AddToss(string key, TossKind kind) =>
            toss.DropDownItems.Add(new ToolStripMenuItem(Lang.L(key), TossIcon(kind), (s, e) => overlay.ToggleToy(kind)) { Checked = overlay.HasToy(kind) });
        AddToss("menu.tossCarrot", TossKind.carrot);
        AddToss("menu.tossOriginium", TossKind.originium);
        AddToss("menu.tossOrundum", TossKind.orundum);
        AddToss("menu.tossSanity", TossKind.sanity);
        AddToss("menu.tossYarn", TossKind.yarn);
        AddToss("menu.tossMouse", TossKind.mouse);
        AddToss("menu.tossFeather", TossKind.feather);
        AddToss("menu.tossFish", TossKind.fish);
        if (overlay.HasYarn)
        {
            toss.DropDownItems.Add(new ToolStripSeparator());
            toss.DropDownItems.Add(new ToolStripMenuItem(Lang.L("menu.tossAwayAll"), null, (s, e) => overlay.RemoveAllToys()));
        }
        l.Add(toss);

        Add(Lang.L("menu.sounds"), () => { model.set.sounds = !model.set.sounds; model.SaveSoon(); model.Sound(Act.meow); }, model.set.sounds); l.Add(new ToolStripSeparator());
        Add(Lang.L("menu.customize"), OpenStudio); Add(Lang.L("menu.quit"), app.Shutdown);
    }
    public void OpenStudio()
    {
        if (studio == null) { studio = new Studio(model); studio.Closed += (o, e) => studio = null; System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(studio); }
        if (studio.WindowState == System.Windows.WindowState.Minimized) studio.WindowState = System.Windows.WindowState.Normal;
        studio.Show(); studio.Activate();
    }
    public void Dispose()
    {
        model.Changed -= Draw; model.HotkeyChanged -= OnHotkeyChanged;
        if (hotkeyRegistered) { Native.UnregisterHotKey(Handle, 1); hotkeyRegistered = false; }
        icon.Visible = false; icon.Dispose();
        foreach (var b in menuThumbs.Values) b.Dispose(); menuThumbs.Clear();
        foreach (var b in tossIcons.Values) b.Dispose(); tossIcons.Clear();
        if (handle != IntPtr.Zero) { Native.DestroyIcon(handle); handle = IntPtr.Zero; }
        DestroyHandle();
    }
}
