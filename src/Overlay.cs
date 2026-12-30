using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

/// A see-through window that always stays on top. Uses a 64px-bucketed surface to eliminate resize churn during smooth shrink transitions.
class Layer : NativeWindow, IDisposable
{
    Surface s; bool captureExcluded;
    static int Bucket(int n) => Math.Max(64, (n + 63) & ~63);
    public Layer(bool clickable) => CreateHandle(new CreateParams { Caption = "Amiya Cursor layer", Style = unchecked((int)0x80000000), ExStyle = 0x80000 | 0x8 | 0x80 | 0x08000000 | (clickable ? 0 : 0x20) });
    public Surface Canvas(int w, int h)
    {
        int bw = Bucket(w), bh = Bucket(h);
        if (s == null || s.w < w || s.h < h || s.w > bw + 192 || s.h > bh + 192)
        {
            s?.Dispose();
            s = new Surface(bw, bh);
        }
        return s;
    }
    public void SetCaptureExclusion(bool exclude)
    {
        if (captureExcluded == exclude || Handle == IntPtr.Zero) return;
        if (Native.SetWindowDisplayAffinity(Handle, exclude ? Native.WDA_EXCLUDEFROMCAPTURE : Native.WDA_NONE))
            captureExcluded = exclude;
    }
    public void Present(int x, int y, double alpha) => Present(x, y, s.w, s.h, alpha);
    public void Present(int x, int y, int w, int h, double alpha)
    {
        int aw = Math.Max(1, Math.Min(w, s.w)), ah = Math.Max(1, Math.Min(h, s.h));
        var at = new Native.POINT { x = x, y = y }; var zero = new Native.POINT(); var size = new Native.SIZE { w = aw, h = ah };
        var b = new Native.BLEND { alpha = (byte)Math.Round(255 * Math.Max(0, Math.Min(1, alpha))), format = 1 };
        Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref at, ref size, s.dc, ref zero, 0, ref b, 2);
    }
    public void Show(bool on) => Native.ShowWindow(Handle, on ? 8 : 0);
    public void Raise() => Native.SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x413);        // other always-on-top windows may have covered us
    public void Dispose() { DestroyHandle(); s?.Dispose(); s = null; }
}

/// Hears clicks (including mouse side buttons X1/X2) and scrolling anywhere on the screen. It never registers for the keyboard.
sealed class Ears : NativeWindow, IDisposable
{
    public int left, right, other, x1, x2, events; public double scroll;
    readonly byte[] buf = new byte[128];
    public Ears()
    {
        CreateHandle(new CreateParams { Parent = (IntPtr)(-3) });
        Native.RegisterRawInputDevices(new[] { new Native.RAWDEVICE { page = 1, usage = 2, flags = 0x100, target = Handle } }, 1, 8 + IntPtr.Size);
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0xFF)
        {
            int n = buf.Length, head = 8 + 2 * IntPtr.Size;
            if (Native.GetRawInputData(m.LParam, 0x10000003, buf, ref n, head) > 0 && BitConverter.ToInt32(buf, 0) == 0)
            {
                events++; int f = BitConverter.ToUInt16(buf, head + 4); short d = BitConverter.ToInt16(buf, head + 6);
                if ((f & 1) != 0) left++; if ((f & 4) != 0) right++; if ((f & 0x10) != 0) other++;
                if ((f & 0x40) != 0) x1++; if ((f & 0x100) != 0) x2++;
                if ((f & 0xC00) != 0) scroll += d / 120.0 * 6;
            }
        }
        base.WndProc(ref m);
    }
    public void Dispose() => DestroyHandle();
}

/// The character on the screen. Runs on its own thread, so a busy settings window never makes it stutter.
sealed class Overlay
{
    readonly Model model; Thread thread; volatile bool stop;
    readonly ConcurrentQueue<Action> todo = new ConcurrentQueue<Action>();
    public Follower follower; public Yarn yarn;
    public volatile int ActiveToyMask;
    public bool HasYarn => ActiveToyMask != 0;
    public bool HasToy(TossKind kind) => (ActiveToyMask & (1 << (int)kind)) != 0;
    public int ActiveToyCount
    {
        get { int m = ActiveToyMask, c = 0; while (m != 0) { m &= m - 1; c++; } return c; }
    }
    volatile int activeToss = -1;
    public TossKind? ActiveTossKind => ActiveToyMask == 0 || activeToss < 0 ? (TossKind?)null : (TossKind)activeToss;
    /// Self-test only: replaces the real mouse, and sees every finished frame.
    public Func<double, MouseSample?> script; public Func<Hearing> hearing = Reach.Now; public Action<double, Surface, Follower> watch; public Action done;
    public Exception failed;

    public Overlay(Model m) { model = m; }
    public void Start()
    {
        if (thread != null) return;
        stop = false; thread = new Thread(() => { try { Loop(); } catch (Exception e) { failed = e; SystemPointer.Restore(true); Program.Oops(e); } }) { IsBackground = true, Name = "cat" };
        thread.SetApartmentState(ApartmentState.STA); thread.Start();
    }
    public void Stop() { if (thread == null) return; stop = true; if (Thread.CurrentThread != thread) thread.Join(3000); thread = null; ActiveToyMask = 0; activeToss = -1; SystemPointer.Restore(); }
    public void ToggleToy(TossKind kind) => todo.Enqueue(() => toggleToyAction?.Invoke(kind));
    public void TossToy(TossKind kind) => todo.Enqueue(() => tossToyAction?.Invoke(kind));
    public void RemoveAllToys() => todo.Enqueue(() => removeAllToysAction?.Invoke());
    public void RemoveToy() => RemoveAllToys();
    public void ToggleYarn() => ToggleToy(TossKind.yarn);

    Action<TossKind> toggleToyAction, tossToyAction;
    Action removeAllToysAction;

    static bool Down(int key) => (Native.GetAsyncKeyState(key) & 0x8000) != 0;

    static long PoseHash(Animator a)
    {
        var p = a.pose; long h = 17;
        void Q(float v, float s) => h = h * 31 + (int)Math.Round(v * s);
        void Q3(V3 v, float s) { Q(v.x, s); Q(v.y, s); Q(v.z, s); }
        Q3(p.hip, 8f); Q3(p.chest, 8f); Q3(p.head, 8f);
        Q3(p.fl, 8f); Q3(p.fr, 8f); Q3(p.hl, 8f); Q3(p.hr, 8f); Q3(p.tailBase, 8f);
        Q(p.headYaw, 60f); Q(p.headPitch, 60f); Q(p.headRoll, 60f); Q(p.earBack, 40f);
        Q(p.tailUp, 40f); Q(p.tailCurl, 40f); Q(p.tailSide, 40f); Q(p.tailSideCurl, 40f);
        Q(p.rollX, 60f); Q(p.rollY, 60f); Q(p.lift, 8f); Q(p.hipR, 8f); Q(p.chestR, 8f);
        Q(p.eyeOpen, 25f); Q(p.mouth, 25f); Q(p.tuck, 30f); Q(p.squash, 60f); Q(p.tailWave, 30f);
        Q(a.bellyLagX, 8f); Q(a.bellyLagY, 8f); Q(a.sleeveLag, 20f); Q(a.mouthLag, 20f);
        h = h * 31 + (int)a.cursorKind;
        h = h * 31 + (a.minimalCursorBadge ? 1 : 0);
        h = h * 31 + (int)a.eggDrop;
        return h;
    }

    void Loop()
    {
        Native.timeBeginPeriod(1);
        using (var win = new Layer(false)) using (var ears = new Ears())
        {
            var toys = new Dictionary<TossKind, Yarn>();
            var toyCooldowns = new Dictionary<TossKind, double>();
            var activeList = new List<Yarn>(8);
            var candidates = new List<(TossKind kind, P2 pos, double cooldownUntil)>(8);
            var removedKinds = new List<TossKind>(8);
            bool hideCapNow = script == null && model.set.hideFromCapture;

            void SyncToyState()
            {
                int mask = 0;
                Yarn first = null;
                foreach (var kv in toys)
                {
                    if (!kv.Value.Present) continue;
                    mask |= 1 << (int)kv.Key;
                    if (first == null) first = kv.Value;
                }
                ActiveToyMask = mask;
                yarn = first;
                if (mask == 0) activeToss = -1;
                else if (activeToss < 0 || (mask & (1 << activeToss)) == 0) activeToss = (int)first.Kind;
            }

            Yarn SpawnOrToss(TossKind kind)
            {
                if (!toys.TryGetValue(kind, out var y))
                {
                    y = new Yarn(() => !toys.Values.Any(t => t.Grabbed));
                    toys[kind] = y;
                }
                y.SetCaptureExclusion(hideCapNow);
                y.Toss(kind);
                toyCooldowns[kind] = 0;
                activeToss = (int)kind;
                SyncToyState();
                return y;
            }

            toggleToyAction = kind =>
            {
                if (toys.TryGetValue(kind, out var y) && y.Present)
                {
                    y.Remove();
                    toys.Remove(kind);
                    toyCooldowns.Remove(kind);
                    SyncToyState();
                }
                else SpawnOrToss(kind);
            };
            tossToyAction = kind => SpawnOrToss(kind);
            removeAllToysAction = () =>
            {
                foreach (var y in toys.Values) y.Remove();
                toys.Clear(); toyCooldowns.Clear();
                SyncToyState();
            };

            follower = new Follower();
            int lastQuoteIdx = -1;
            follower.pickQuote = () =>
            {
                var quotes = model.Current.MultiQuotes();
                if (quotes == null || quotes.Length == 0) return model.Current.Says;
                if (quotes.Length == 1) return quotes[0];
                int idx = Math.Min(quotes.Length - 1, (int)M.random(0, quotes.Length));
                if (idx == lastQuoteIdx) idx = (idx + 1) % quotes.Length;
                lastQuoteIdx = idx;
                follower.anim.quoteIndex = idx;
                return quotes[idx];
            };

            Native.GetCursorPos(out var at); double S = Native.Scale(at), before = 0, slow = 1, cursorPoll = 1, raise = 0, fade = 1, occFade = 1, scripted = 0;
            double edgeOffX = 0, edgeOffY = 0;
            win.SetCaptureExclusion(hideCapNow);
            follower.jump(new P2(at.x / S + 60, -at.y / S + 30)); win.Canvas(8, 8).Clear(); win.Present(at.x, at.y, 8, 8, 0); win.Show(true);
            float? volume = SystemVolume.Read(), said = null;
            bool busy = false, menu = false, typing = false, away = false, swapped = false, deaf = false, onBattery = false;
            CursorKind cursorKind = CursorKind.normal;
            uint lastInput = 0; string pointer = "";

            // Zero-redraw visual state snapshot for idle/sleep/hidden skip
            string prevStyleKey = null; int prevLeft = 0, prevTop = 0, prevW = 0, prevH = 0, prevOxQ = 0, prevOyQ = 0, prevHeadQ = 0, prevTimeBucket = -1, frameSeq = 0;
            byte prevFadeByte = 0; Act prevAct = Act.idle; EyeMode prevEyes = EyeMode.open; long prevPoseHash = 0; bool prevEffects = false, presentedHidden = false;

            var clock = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                while (!stop)
                {
                    double frameStart = clock.Elapsed.TotalSeconds;
                    while (Native.PeekMessage(out var msg, IntPtr.Zero, 0, 0, 1)) { Native.TranslateMessage(ref msg); Native.DispatchMessage(ref msg); }
                    hideCapNow = script == null && model.set.hideFromCapture;
                    while (todo.TryDequeue(out var job)) job();
                    double now = clock.Elapsed.TotalSeconds, dt = Math.Max(0.001, Math.Min(0.05, now - before)); before = now; slow += dt; cursorPoll += dt; raise += dt;
                    if (Native.GetCursorPos(out var spot)) at = spot;       // refused on the permission screen: stay where we were

                    // Smooth per-frame multi-monitor DPI transition without wiping trail or triggering a visual jump
                    double s2 = Native.Scale(at);
                    if (Math.Abs(s2 - S) > 1e-4) { follower.RescaleDpi(S, s2); S = s2; }

                    win.SetCaptureExclusion(hideCapNow);
                    foreach (var y in toys.Values) y.SetCaptureExclusion(hideCapNow);

                    // 30ms cursor semantic classification poll
                    if (cursorPoll >= 0.03)
                    {
                        cursorPoll = 0;
                        var ci = new Native.CURSORINFO { size = System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.CURSORINFO)) };
                        bool known = Native.GetCursorInfo(ref ci);
                        cursorKind = known ? SystemPointer.Classify(ci.cursor) : CursorKind.normal;
                        busy = cursorKind == CursorKind.busy;
                    }

                    if (slow > 0.2)     // things that only need checking a few times a second
                    {
                        slow = 0; swapped = Native.GetSystemMetrics(23) != 0;
                        onBattery = Native.IsOnBattery();
                        var v = SystemVolume.Read(); if (v is float a && volume is float b && Math.Abs(a - b) > 0.004f) said = a; volume = v;
                        var gt = new Native.GUITHREAD { size = System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.GUITHREAD)) };
                        menu = Native.GetGUIThreadInfo(0, ref gt) && (gt.flags & 0x14) != 0;
                        bool pausedApp = script == null && model.IsPausedApp(Reach.ForegroundProcessName());
                        away = (script == null && Native.SHQueryUserNotificationState(out int q) == 0 && q == 3) || pausedApp;       // fullscreen game or whitelisted app
                        var hears = script == null ? hearing() : Hearing.all; deaf = hears != Hearing.all; away |= hears == Hearing.elsewhere;
                        if (!away) win.Raise();     // the taskbar comes forward whenever it is used
                    }
                    // Something was typed if Windows saw input and the mouse did nothing. No key is ever read.
                    // Windows hides clicks in administrator programs from us, so there the guess would be wrong.
                    var li = new Native.LASTINPUT { size = 8 }; Native.GetLastInputInfo(ref li); bool typed = li.time != lastInput && ears.events == 0; lastInput = li.time;

                    string takeover = model.EffectiveTakeover;

                    // Pick round-robin desktop toy target for the pet from all active non-grabbed toys
                    candidates.Clear();
                    foreach (var kv in toys)
                    {
                        var y = kv.Value;
                        if (!y.Present || y.Grabbed) continue;
                        double cd = toyCooldowns.TryGetValue(kv.Key, out var until) ? until : 0;
                        var pt = y.PositionPx;
                        candidates.Add((kv.Key, new P2(pt.x / S, -pt.y / S), cd));
                    }
                    TossKind? chasedKind = null;
                    P2? toyLogical = null;
                    if (ToyArena.PickNextTarget(follower.pos, candidates, now, out var pickedKind, out var pickedPos))
                    {
                        chasedKind = pickedKind;
                        toyLogical = pickedPos;
                    }

                    MouseSample m;
                    if (script != null) { scripted += dt; if (!(script(scripted) is MouseSample x)) { done?.Invoke(); return; } m = x; }
                    else
                    {
                        m = new MouseSample
                        {
                            p = new P2(at.x / S, -at.y / S),
                            left = Down(swapped ? 2 : 1), right = Down(swapped ? 1 : 2), other = Down(4),
                            leftClicks = swapped ? ears.right : ears.left, rightClicks = swapped ? ears.left : ears.right, otherClicks = ears.other,
                            x1Clicks = ears.x1, x2Clicks = ears.x2,
                            scroll = ears.scroll, volume = said, busy = busy, small = menu, typed = typed,
                            cursorKind = cursorKind, tossedToy = toyLogical,
                            eggDrop = model.EffectiveEggDrop, minimalCursorBadge = takeover == "allMinimal"
                        };
                        said = null;
                    }
                    if (typed && !deaf && model.set.hideTyping && follower.mouseRest > 0.3) typing = true;
                    bool autoTranslucent = cursorKind == CursorKind.text || cursorKind == CursorKind.cross || cursorKind == CursorKind.custom || menu;
                    if (script == null) m.suppressIdle = typing || away || autoTranslucent;
                    ears.left = ears.right = ears.other = ears.x1 = ears.x2 = ears.events = 0; ears.scroll = 0;

                    var cur = model.Current;
                    double k = model.set.size / 100;
                    follower.size = k; follower.allowSleep = model.set.naps; follower.toy = Toys.Read(model.set.toy);
                    follower.animal = cur.animal; follower.shakeSensitivity = model.set.shakeSensitivity; follower.occasionalBubbles = model.set.occasionalBubbles;
                    var was = follower.pos; follower.step(dt, m);
                    if (follower.battedToy is P2 bt && chasedKind is TossKind bk && toys.TryGetValue(bk, out var hitToy) && hitToy.Present)
                    {
                        hitToy.BatByPet(bt.x, -bt.y, S);
                        toyCooldowns[bk] = now + M.random(2.5, 6.0);
                    }
                    if (script == null && follower.cue is Act cue) model.Sound(cue);
                    if (follower.mouseRest < 0.05 || deaf) typing = false;

                    // Replace system pointers according to takeover mode & dot style. Restored immediately when paused/away.
                    string dotStyle = typing ? "none" : model.EffectiveDotStyle;
                    string want = script != null || !model.set.hidePointer || away ? "own" : takeover + "|" + dotStyle + "@" + S.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
                    if (want != pointer || raise > 2) { if (want == "own") SystemPointer.Restore(); else SystemPointer.Replace(takeover, dotStyle, S); pointer = want; }
                    if (raise > 2) raise = 0;

                    fade += ((typing || away ? 0 : 1) - fade) * (1 - Math.Exp(-10 * dt));
                    double targetOcc = (cursorKind == CursorKind.text || cursorKind == CursorKind.cross) ? 0.44 : cursorKind == CursorKind.custom ? 0.50 : 1.0;
                    occFade += (targetOcc - occFade) * (1 - Math.Exp(-12 * dt));
                    double effAlpha = fade * (script != null ? 1.0 : occFade) * model.set.opacity;

                    double z = S * k * follower.shrink, x0 = follower.pos.x * S - Rig.OriginX * z, y0 = -follower.pos.y * S + Rig.OriginY * z;
                    int left = (int)Math.Floor(x0), bottom = (int)Math.Ceiling(y0), w = (int)Math.Ceiling(Rig.CanvasW * z) + 1, h = (int)Math.Ceiling(Rig.CanvasH * z) + 1;
                    int top = bottom - h;

                    // Soft screen-edge avoidance so half-body or speech bubbles never clip at monitor borders
                    int drawLeft = left, drawTop = top;
                    if (script == null)
                    {
                        var mi = new Native.MONITORINFO { size = 40 };
                        if (Native.GetMonitorInfo(Native.MonitorFromPoint(at, 2), ref mi))
                        {
                            var mon = mi.all;
                            int padX = (int)Math.Round(34 * z), padTop = (int)Math.Round(10 * z), padBot = (int)Math.Round(24 * z);
                            int minL = mon.l - padX, maxL = mon.r - w + padX;
                            int minT = mon.t - padTop, maxT = mon.b - h + padBot;
                            int wantOffX = (maxL >= minL ? Math.Max(minL, Math.Min(maxL, left)) : left) - left;
                            int wantOffY = (maxT >= minT ? Math.Max(minT, Math.Min(maxT, top)) : top) - top;
                            double blend = 1 - Math.Exp(-18 * dt);
                            edgeOffX += (wantOffX - edgeOffX) * blend;
                            edgeOffY += (wantOffY - edgeOffY) * blend;
                            drawLeft = left + (int)Math.Round(edgeOffX);
                            drawTop = top + (int)Math.Round(edgeOffY);
                        }
                    }

                    if (fade > 0.01 || script != null)
                    {
                        presentedHidden = false;
                        var anim = follower.anim;
                        float ox = (float)((left - x0) / z), oy = (float)((y0 - bottom) / z);
                        byte fadeByte = (byte)Math.Round(255 * Math.Max(0, Math.Min(1, effAlpha)));
                        bool effectsActive = Effects.Active(anim);
                        bool fastEffect = anim.toyShow > 0.02f || anim.sprinting || !string.IsNullOrEmpty(anim.sayText) || anim.act == Act.leftPaw || anim.act == Act.rightPaw || anim.act == Act.bothPaws || anim.act == Act.meow || anim.act == Act.purr || anim.act == Act.fall || anim.act == Act.loading || anim.act == Act.sing || anim.cursorKind == CursorKind.no;
                        bool steadyRest = !fastEffect && (anim.act == Act.sleep || ((anim.act == Act.idle || anim.act == Act.sit) && follower.idle > 1.2));
                        int timeBucket = !steadyRest || script != null || watch != null ? ++frameSeq : (anim.act == Act.sleep ? (int)(anim.time * 8f) : (int)(anim.time * 12f));
                        int oxQ = (int)Math.Round(ox * 40f), oyQ = (int)Math.Round(oy * 40f), headQ = (int)Math.Round((anim.heading + anim.spin) * 160f);
                        long poseHash = PoseHash(anim);
                        string styleKey = cur.Key;

                        bool sameFrame = script == null && watch == null && steadyRest
                            && styleKey == prevStyleKey && drawLeft == prevLeft && drawTop == prevTop && w == prevW && h == prevH
                            && oxQ == prevOxQ && oyQ == prevOyQ && fadeByte == prevFadeByte && anim.act == prevAct
                            && headQ == prevHeadQ && anim.eyes == prevEyes && poseHash == prevPoseHash
                            && effectsActive == prevEffects && timeBucket == prevTimeBucket;

                        if (!sameFrame)
                        {
                            var c = win.Canvas(w, h); Still.Live(c, anim, cur, (float)z, ox, oy, false, w, h);
                            win.Present(drawLeft, drawTop, w, h, effAlpha); watch?.Invoke(scripted, c, follower);
                            prevStyleKey = styleKey; prevLeft = drawLeft; prevTop = drawTop; prevW = w; prevH = h;
                            prevOxQ = oxQ; prevOyQ = oyQ; prevFadeByte = fadeByte; prevAct = anim.act;
                            prevHeadQ = headQ; prevEyes = anim.eyes; prevPoseHash = poseHash;
                            prevEffects = effectsActive; prevTimeBucket = timeBucket;
                        }
                    }
                    else if (!presentedHidden)
                    {
                        win.Present(drawLeft, drawTop, w, h, 0);
                        presentedHidden = true; prevStyleKey = null;
                    }

                    // Step physics for all active desktop toys, prune dismissed ones, resolve pairwise soft elastic collisions, then render
                    removedKinds.Clear();
                    activeList.Clear();
                    foreach (var kv in toys)
                    {
                        kv.Value.StepPhysics(dt, at, m.left, S);
                        if (!kv.Value.Present) removedKinds.Add(kv.Key);
                        else activeList.Add(kv.Value);
                    }
                    foreach (var rk in removedKinds) { toys.Remove(rk); toyCooldowns.Remove(rk); }
                    for (int i = 0; i < activeList.Count; i++)
                        for (int j = i + 1; j < activeList.Count; j++)
                            Yarn.Collide(activeList[i], activeList[j]);
                    bool anyToyMoving = false;
                    foreach (var y in activeList)
                    {
                        y.RenderIfNeeded();
                        if (y.Moving) anyToyMoving = true;
                    }
                    SyncToyState();

                    // Frame pacing: respect FPS cap + automatic <=60 FPS battery saver, dropping rate further while napping/idle.
                    int effCap = model.set.fpsCap;
                    if (onBattery && model.set.batterySaver) effCap = effCap <= 0 ? 60 : Math.Min(effCap, 60);
                    bool quiet = follower.idle > 1.5 && M.hypot(follower.pos.x - was.x, follower.pos.y - was.y) < 0.05 && !anyToyMoving && !follower.chasingToy && follower.anim.act != Act.play && follower.anim.act != Act.sing && !follower.anim.sprinting;
                    if (script != null) Thread.Sleep(8);
                    else if (follower.anim.act == Act.sleep && follower.idle > 45 || fade < 0.01) Thread.Sleep(55);
                    else if (quiet) Thread.Sleep(26);
                    else if (effCap > 0)
                    {
                        double targetSec = 1.0 / effCap;
                        double rem = targetSec - (clock.Elapsed.TotalSeconds - frameStart);
                        if (rem > 0.002) Thread.Sleep((int)Math.Floor((rem - 0.001) * 1000));
                        while (clock.Elapsed.TotalSeconds - frameStart < targetSec) Thread.SpinWait(64);
                    }
                    else if (Native.DwmFlush() != 0) Thread.Sleep(15);
                }
            }
            finally
            {
                foreach (var y in toys.Values) y.Remove();
                toys.Clear(); toyCooldowns.Clear();
                ActiveToyMask = 0; activeToss = -1; yarn = null;
                toggleToyAction = null; tossToyAction = null; removeAllToysAction = null;
            }
        }
    }
}

/// Pure-logic multi-toy arena helper (at most 1 per TossKind, elastic collisions, round-robin target selection) for live Overlay and headless SelfTest.
sealed class ToyArena
{
    readonly HashSet<TossKind> active = new HashSet<TossKind>();
    public int Count => active.Count;
    public bool Has(TossKind kind) => active.Contains(kind);
    public bool TryToggle(TossKind kind) { if (active.Remove(kind)) return false; active.Add(kind); return true; }
    public void Clear() => active.Clear();

    static void ClampSpeed(ref double vx, ref double vy, double top)
    {
        if (double.IsNaN(vx) || double.IsInfinity(vx)) vx = 0;
        if (double.IsNaN(vy) || double.IsInfinity(vy)) vy = 0;
        double s = M.hypot(vx, vy);
        if (s > top && s > 1e-6) { double r = top / s; vx *= r; vy *= r; }
    }

    /// Resolves soft elastic collision (e = 0.78, speed clamped <= 1400 * scale) between two circular toys. Returns true if overlapping.
    public static bool ResolveCollision(
        ref double x1, ref double y1, ref double vx1, ref double vy1, bool grab1,
        ref double x2, ref double y2, ref double vx2, ref double vy2, bool grab2,
        double radius, double scale)
    {
        double sc = Math.Max(0.5, scale);
        double minDist = 2.0 * Math.Max(1.0, radius) * sc;
        double dx = x2 - x1, dy = y2 - y1;
        if (double.IsNaN(dx) || double.IsNaN(dy)) return false;
        double dist = M.hypot(dx, dy);
        if (dist >= minDist) return false;

        double nx = dist > 1e-6 ? dx / dist : 1.0;
        double ny = dist > 1e-6 ? dy / dist : 0.0;
        double overlap = minDist - dist;

        if (!grab1 && !grab2)
        {
            x1 -= nx * overlap * 0.5; y1 -= ny * overlap * 0.5;
            x2 += nx * overlap * 0.5; y2 += ny * overlap * 0.5;
        }
        else if (grab1 && !grab2)
        {
            x2 += nx * overlap; y2 += ny * overlap;
        }
        else if (!grab1 && grab2)
        {
            x1 -= nx * overlap; y1 -= ny * overlap;
        }

        double vn = (vx2 - vx1) * nx + (vy2 - vy1) * ny;
        if (vn < 0)
        {
            const double e = 0.78;
            if (!grab1 && !grab2)
            {
                double j = -(1.0 + e) * vn * 0.5;
                vx1 -= j * nx; vy1 -= j * ny;
                vx2 += j * nx; vy2 += j * ny;
            }
            else if (grab1 && !grab2)
            {
                double j = -(1.0 + e) * vn;
                vx2 += j * nx; vy2 += j * ny;
            }
            else if (!grab1 && grab2)
            {
                double j = -(1.0 + e) * vn;
                vx1 -= j * nx; vy1 -= j * ny;
            }
        }

        double maxSp = 1400.0 * sc;
        ClampSpeed(ref vx1, ref vy1, maxSp);
        ClampSpeed(ref vx2, ref vy2, maxSp);
        return true;
    }

    /// Picks the nearest off-cooldown toy for the pet to chase (or the soonest-available toy if all are cooling down).
    public static bool PickNextTarget(
        P2 petPos,
        IEnumerable<(TossKind kind, P2 pos, double cooldownUntil)> candidates,
        double now,
        out TossKind picked,
        out P2 pickedPos)
    {
        picked = default; pickedPos = default;
        if (candidates == null) return false;
        bool hasReady = false, hasCool = false;
        double bestReadyDist = double.MaxValue;
        double bestCoolUntil = double.MaxValue, bestCoolDist = double.MaxValue;
        TossKind readyKind = default, coolKind = default;
        P2 readyPos = default, coolPos = default;

        foreach (var c in candidates)
        {
            double d = M.hypot(c.pos.x - petPos.x, c.pos.y - petPos.y);
            if (c.cooldownUntil <= now)
            {
                if (!hasReady || d < bestReadyDist)
                {
                    hasReady = true; bestReadyDist = d; readyKind = c.kind; readyPos = c.pos;
                }
            }
            else
            {
                if (!hasCool || c.cooldownUntil < bestCoolUntil - 1e-6 || (Math.Abs(c.cooldownUntil - bestCoolUntil) <= 1e-6 && d < bestCoolDist))
                {
                    hasCool = true; bestCoolUntil = c.cooldownUntil; bestCoolDist = d; coolKind = c.kind; coolPos = c.pos;
                }
            }
        }
        if (hasReady) { picked = readyKind; pickedPos = readyPos; return true; }
        if (hasCool) { picked = coolKind; pickedPos = coolPos; return true; }
        return false;
    }
}

/// A tossable desktop toy (all 8 TossKind props). Drag it, throw it, collide it, or watch the pet chase & bat it! Screen pixels, y down.
sealed class Yarn
{
    sealed class Ball : Layer
    {
        public Action grab, away; public Ball() : base(true) { }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x201) grab(); else if (m.Msg == 0x204) { away(); return; } base.WndProc(ref m); }
    }
    readonly Func<bool> canGrab;
    Ball win; double x, y, vx, vy, spin, lx, ly, S = 1, animTime; bool grabbed, gone, red, captureExcluded, dirty, wasMoving; int lastAnimTick = -1;
    TossKind paintedKind = TossKind.yarn;
    const double R = 17;
    public TossKind Kind { get; private set; } = TossKind.yarn;
    public bool Present => win != null;
    public bool Moving => win != null && (grabbed || M.hypot(vx, vy) > 3);
    public bool Grabbed => grabbed;
    public Native.POINT PositionPx => new Native.POINT { x = (int)Math.Round(x), y = (int)Math.Round(y) };

    public Yarn(Func<bool> canGrab = null) { this.canGrab = canGrab; }

    public void SetCaptureExclusion(bool exclude)
    {
        captureExcluded = exclude;
        win?.SetCaptureExclusion(exclude);
    }

    public void BatByPet(double dirX, double dirY, double scale)
    {
        if (win == null || grabbed) return;
        double len = M.hypot(dirX, dirY);
        if (len < 1e-4) { dirX = M.random(-1, 1); dirY = M.random(-1, 1); len = Math.Max(M.hypot(dirX, dirY), 1e-3); }
        double impulse = M.random(520, 760) * Math.Max(0.75, scale);
        vx = dirX / len * impulse;
        vy = dirY / len * impulse;
        dirty = true;
    }

    public static void Collide(Yarn a, Yarn b)
    {
        if (a == null || b == null || !a.Present || !b.Present) return;
        double oldVxA = a.vx, oldVxB = b.vx;
        if (ToyArena.ResolveCollision(ref a.x, ref a.y, ref a.vx, ref a.vy, a.grabbed, ref b.x, ref b.y, ref b.vx, ref b.vy, b.grabbed, R, Math.Max(a.S, b.S)))
        {
            a.spin += (a.vx - oldVxA) * 0.004;
            b.spin += (b.vx - oldVxB) * 0.004;
            a.dirty = true; b.dirty = true;
        }
    }

    public void Toss(TossKind kind = TossKind.yarn)
    {
        Native.GetCursorPos(out var p); S = Native.Scale(p); gone = false; Kind = kind; dirty = true; animTime = 0;
        if (win == null)
        {
            win = new Ball
            {
                grab = () => { if (canGrab == null || canGrab()) { grabbed = true; vx = vy = 0; } },
                away = () => gone = true
            };
        }
        win.SetCaptureExclusion(captureExcluded);
        x = lx = p.x; y = ly = p.y; vx = M.random(380, 620) * (M.random(0, 1) < 0.5 ? 1 : -1) * S; vy = M.random(-300, 300) * S;
        Paint(); win.Show(true); win.Raise();
    }
    public void Remove() { win?.Dispose(); win = null; grabbed = false; }

    public void Step(double dt, Native.POINT p, bool held, double scale) { StepPhysics(dt, p, held, scale); RenderIfNeeded(); }

    public void StepPhysics(double dt, Native.POINT p, bool held, double scale)
    {
        if (win == null) return;
        if (gone) { Remove(); return; }
        animTime += dt;
        double sNow = Native.Scale(new Native.POINT { x = (int)x, y = (int)y });
        if (Math.Abs(sNow - S) > 1e-4) { S = sNow; dirty = true; }
        double px = (p.x - lx) / dt, py = (p.y - ly) / dt, r = R * S; lx = p.x; ly = p.y; wasMoving = Moving;
        if (grabbed)
        {
            if (held) { vx += (px - vx) * 0.35; vy += (py - vy) * 0.35; spin += (p.x - x) / r; x = p.x; y = p.y; }
            else { grabbed = false; double s = M.hypot(vx, vy), top = 1600 * S; if (s > top) { vx *= top / s; vy *= top / s; } }
        }
        else
        {
            double ox = x - p.x, oy = y - p.y, d = M.hypot(ox, oy), sp = M.hypot(px, py);
            if (!held && d < r + 4 && sp > 420 * S) { double n = Math.Max(d, 1), push = Math.Min(700 * S, sp * 0.45); vx = ox / n * push * 0.4 + px / sp * push; vy = oy / n * push * 0.4 + py / sp * push; }
            x += vx * dt; y += vy * dt; spin += vx * dt / r; double f = Math.Exp(-1.5 * dt); vx *= f; vy *= f;
            if (M.hypot(vx, vy) < 3) vx = vy = 0;
            var i = new Native.MONITORINFO { size = 40 }; Native.GetMonitorInfo(Native.MonitorFromPoint(new Native.POINT { x = (int)x, y = (int)y }, 2), ref i); var b = i.work;
            if (x < b.l + r) { x = b.l + r; vx = Math.Abs(vx) * 0.7; } if (x > b.r - r) { x = b.r - r; vx = -Math.Abs(vx) * 0.7; }
            if (y < b.t + r) { y = b.t + r; vy = Math.Abs(vy) * 0.7; } if (y > b.b - r) { y = b.b - r; vy = -Math.Abs(vy) * 0.7; }
        }
    }

    public void RenderIfNeeded()
    {
        if (win == null) return;
        bool animated = Kind != TossKind.carrot && Kind != TossKind.yarn;
        int animTick = (int)(animTime * 20);
        bool animDirty = animated && animTick != lastAnimTick;
        if (dirty || Moving || wasMoving || paintedKind != Kind || (Kind == TossKind.yarn && red != Model.Red) || animDirty) Paint();
    }

    void Paint()
    {
        red = Model.Red; paintedKind = Kind; dirty = false; lastAnimTick = (int)(animTime * 20);
        int n = (int)Math.Ceiling(76 * S); var c = win.Canvas(n, n); c.Clear();
        using (var g = Graphics.FromImage(c.bmp))
        using (var ground = new SolidBrush(Color.FromArgb(36, 0, 0, 0)))
        {
            g.SetClip(new Rectangle(0, 0, n, n));
            Effects.Setup(g, n, (float)S);
            g.FillEllipse(ground, 22, 12, 32, 10);
            Toys.DrawTossItem(g, Kind, 38f, 38f, 1.44f, (float)(-spin), (float)animTime, red);
        }
        win.Present((int)Math.Round(x - n / 2.0), (int)Math.Round(y - n / 2.0), n, n, 1);
    }
}
