using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Threading;

/// The Mac app's checks, plus a few that only make sense on Windows. A scripted mouse is used, so the real pointer never moves.
static class SelfTest
{
    static readonly StringBuilder log = new StringBuilder(); static bool ok = true;
    static void Check(string n, bool b, object note = null) { log.AppendLine((b ? "PASS " : "FAIL ") + n + "  " + note); ok &= b; }
    static MouseSample At(double x, double y) => new MouseSample { p = new P2(x, y) };
    static HashSet<Act> Go(double secs, Follower f, Func<double, int, MouseSample> g) { var s = new HashSet<Act>(); for (int i = 0; i < (int)(secs * 60); i++) { f.step(1 / 60.0, g(i / 60.0, i)); s.Add(f.anim.act); } return s; }
    static Follower Fresh() { var f = new Follower { size = 0.72 }; f.jump(new P2(500, 500)); Go(1.5, f, (t, i) => At(500, 500)); return f; }
    static List<Act> Cues(double secs, Func<double, int, MouseSample> g) { var f = Fresh(); var l = new List<Act>(); for (int i = 0; i < (int)(secs * 60); i++) { f.step(1 / 60.0, g(i / 60.0, i)); if (f.cue is Act a) l.Add(a); } return l; }

    public static bool Logic(string path)
    {
        var f = Fresh(); Check("settles to idle", f.anim.act == Act.idle, f.anim.act);
        var paw = Rig.ProjectGround(M.cos(f.anim.heading) * 33, M.sin(f.anim.heading) * 33);
        Check("paws rest on the pointer", M.hypot(f.pos.x + paw.x * 0.72 - 500, f.pos.y + paw.y * 0.72 - 501) < 2);
        foreach (var (n, x, y) in new[] { ("right", 900.0, 500.0), ("left", 100, 500), ("up", 500, 900), ("down", 500, 100) }) { f = Fresh(); var r = Go(0.6, f, (t, i) => At(x, y)); Check("runs " + n, r.Contains(Act.run)); Check("catches up " + n, M.hypot(f.pos.x - x, f.pos.y - y) < 45, f.gap); }
        foreach (var (n, a) in new[] { ("right", 0f), ("left", M.PI), ("up", M.PI / 2), ("down", -M.PI / 2) }) foreach (var v in new[] { 60.0, 150, 400 })
            { f = Fresh(); Go(1, f, (t, i) => At(500 + Math.Cos(a) * v * t, 500 + Math.Sin(a) * v * t)); Check($"faces {n} when going {n} at {v}", M.abs(M.wrapAngle(f.anim.heading - a)) < 0.3f, f.anim.heading); }
        f = Fresh(); float worst = 0; Go(20, f, (t, i) =>
        {
            var m = At(500 + 380 * Math.Sin(t * 3.1) * Math.Cos(t * 1.7), 500 + 300 * Math.Sin(t * 2.3)); m.leftClicks = i % 47 == 0 ? 1 : 0; m.scroll = i % 200 < 30 ? 6 : 0;
            var p = f.anim.pose; worst = new[] { worst, p.head.Length, p.hip.Length, p.chest.Length, p.fl.Length }.Max(); if (float.IsNaN(worst)) worst = 999; return m;
        }); Check("body holds together", worst < 95, worst);
        f = Fresh(); for (int i = 0; i < 40; i++) { var m = At(900, 500); m.leftClicks = 1; f.step(0.5, m); } Check("survives a slow computer", f.anim.pose.head.Length < 95);
        f = Fresh(); Check("slow move walks", Go(1, f, (t, i) => At(500 + 90 * t, 500)).Contains(Act.walk));
        MouseSample Still500(Action<int, Box> c, int i) { var b = new Box { m = At(500, 500) }; c(i, b); return b.m; }
        bool Does(double secs, Act a, Action<int, Box> c) { f = Fresh(); return Go(secs, f, (t, i) => Still500(c, i)).Contains(a); }
        Check("left click", Does(0.1, Act.leftPaw, (i, b) => b.m.leftClicks = i == 2 ? 1 : 0)); Check("right click", Does(0.1, Act.rightPaw, (i, b) => b.m.rightClicks = i == 2 ? 1 : 0)); Check("middle click", Does(0.1, Act.bothPaws, (i, b) => b.m.otherClicks = i == 2 ? 1 : 0));
        f = Fresh(); Check("drag", Go(0.5, f, (t, i) => { var m = At(500 + 100 * t, 500); m.left = true; m.leftClicks = i == 0 ? 1 : 0; return m; }).Contains(Act.drag));
        Go(1, f, (t, i) => At(550, 500)); Check("drag ends", f.anim.act == Act.idle, f.anim.act);
        Check("scroll rolls", Does(0.4, Act.roll, (i, b) => b.m.scroll = 4)); Go(1, f, (t, i) => At(500, 500)); Check("roll ends", f.anim.act == Act.idle, f.anim.act);
        Check("volume talks", Does(0.1, Act.meow, (i, b) => b.m.volume = i == 1 ? 0.5f : (float?)null)); Check("busy waits", Does(0.2, Act.loading, (i, b) => b.m.busy = true));
        f = Fresh(); var s = Go(1.6, f, (t, i) => At(500 + 35 * Math.Sin(t * 2 * Math.PI * 3), 500)); Check("gentle shake purrs", s.Contains(Act.purr) && !s.Contains(Act.fall));
        f = Fresh(); s = Go(1.6, f, (t, i) => At(500 + 150 * Math.Sin(t * 2 * Math.PI * 4), 500)); Check("hard shake falls", s.Contains(Act.fall) && !s.Contains(Act.purr));
        {
            f = Fresh(); for (int i = 0; i < 200 && f.anim.act != Act.purr; i++) f.step(1 / 60.0, At(500 + 35.0 * Math.Sin(i / 60.0 * 2 * Math.PI * 3.0), 500));
            int stalls = 0, busy = 0; double far = 0; for (int i = 0; i < 100; i++) { double q = i / 60.0 * 2.2; var p = f.pos; f.step(1 / 60.0, At(500 + 400 * Math.Sin(q), 900 - 400 * Math.Cos(q))); if (f.anim.act == Act.purr) busy++; if (i > 30) { far = Math.Max(far, f.gap); if (M.hypot(f.pos.x - p.x, f.pos.y - p.y) < 2) stalls++; } }
            Check("glides along while purring", stalls == 0 && busy == 100 && far < 260, $"{stalls} stalls, {busy} frames, {far:0} away");
        }
        {
            f = Fresh(); for (int i = 0; i < 200 && f.anim.act != Act.fall; i++) f.step(1 / 60.0, At(500 + 150.0 * Math.Sin(i / 60.0 * 2 * Math.PI * 4.0), 500));
            var dizzyPos = f.pos; var away = new P2(dizzyPos.x + 600, dizzyPos.y + 180);
            int dizzyFrames = 0; double maxDrift = 0; bool stayedFall = f.anim.act == Act.fall;
            for (int i = 0; i < 200 && !f.anim.finished; i++)
            {
                var m = At(away.x, away.y);
                if (i == 10) m.leftClicks = 1;
                if (i >= 10 && i <= 35) { m.left = true; m.p = new P2(away.x + (i - 10) * 2, away.y); }
                if (i == 50) m.rightClicks = 1;
                if (i == 70) m.otherClicks = 1;
                if (i == 90) m.scroll = 6;
                if (i == 110) m.volume = 0.7f;
                f.step(1 / 60.0, m); dizzyFrames++;
                stayedFall &= f.anim.act == Act.fall;
                maxDrift = Math.Max(maxDrift, M.hypot(f.pos.x - dizzyPos.x, f.pos.y - dizzyPos.y));
            }
            Check("stays put while dizzy", stayedFall && dizzyFrames > 140 && maxDrift < 0.01, $"{dizzyFrames} frames, drift {maxDrift:0.000}, act {f.anim.act}");
            bool sawRun = false; double maxStep = 0, totalMoved = 0;
            for (int i = 0; i < 21; i++)
            {
                var prev = f.pos; f.step(1 / 60.0, At(away.x, away.y));
                double d = M.hypot(f.pos.x - prev.x, f.pos.y - prev.y);
                maxStep = Math.Max(maxStep, d); totalMoved += d;
                if (f.anim.act == Act.run) sawRun = true;
            }
            float wantHeading = (float)Math.Atan2((away.y - f.pos.y) / 0.62, away.x - f.pos.x);
            float headingErr = M.abs(M.wrapAngle(f.anim.heading - wantHeading));
            Check("sprints to mouse after dizzy recovery", sawRun && headingErr < 0.25f && totalMoved > 80 && maxStep < 25 && f.gap > 150, $"run={sawRun}, hErr={headingErr:0.00}, moved={totalMoved:0}, maxStep={maxStep:0.0}, gap={f.gap:0}");
            Go(1.05, f, (t, i) => At(away.x, away.y));
            double arrivedGap = f.gap;
            Go(0.8, f, (t, i) => At(away.x, away.y));
            Check("catches up after dizzy recovery", arrivedGap < 45 && f.anim.act == Act.idle, $"gap={arrivedGap:0.0}, act={f.anim.act}");
        }
        {
            // Post-dizzy click MUST NOT teleport: keeps 360-degree capped sprint back to cursor!
            var fc = Fresh(); for (int i = 0; i < 200 && fc.anim.act != Act.fall; i++) fc.step(1 / 60.0, At(500 + 150.0 * Math.Sin(i / 60.0 * 2 * Math.PI * 4.0), 500));
            var awayC = new P2(fc.pos.x + 620, fc.pos.y + 140);
            for (int i = 0; i < 220 && !fc.anim.finished; i++) fc.step(1 / 60.0, At(awayC.x, awayC.y));
            double maxClickStep = 0; bool stayedSprint = true;
            for (int i = 0; i < 24; i++)
            {
                var prev = fc.pos; var m = At(awayC.x, awayC.y);
                if (i == 0 || i == 6 || i == 12) { m.leftClicks = 1; m.left = true; }
                if (i == 16) m.rightClicks = 1;
                fc.step(1 / 60.0, m);
                maxClickStep = Math.Max(maxClickStep, M.hypot(fc.pos.x - prev.x, fc.pos.y - prev.y));
                if (i < 16 && fc.gap > 80) stayedSprint &= fc.anim.act == Act.run && fc.anim.sprinting;
            }
            Go(1.2, fc, (t, i) => At(awayC.x, awayC.y));
            Check("clicking after dizzy recovery never teleports and keeps capped sprint", stayedSprint && maxClickStep > 5 && maxClickStep < 25 && fc.gap < 45, $"sprint={stayedSprint}, maxStep={maxClickStep:0.0}, gap={fc.gap:0.0}");
        }
        f = Fresh(); s = Go(45, f, (t, i) => At(500, 500)); Check("sits, then sleeps", s.Contains(Act.sit) && f.anim.act == Act.sleep); Check("wakes", Go(0.3, f, (t, i) => At(530, 500)).Contains(Act.wake));
        f = Fresh(); f.allowSleep = false; var idleMix = Go(70, f, (t, i) => At(500, 500));
        Check("no nap when off, includes singing or stretching during idle", !idleMix.Contains(Act.sleep) && (idleMix.Contains(Act.sing) || idleMix.Contains(Act.stretch)), string.Join(",", idleMix));
        Follower Left(Plaything toy) { var q = Fresh(); q.toy = toy; return q; }
        f = Left(Plaything.yarn); Check("does not play too soon", !Go(8, f, (t, i) => At(500, 500)).Contains(Act.play)); s = Go(23, f, (t, i) => At(500, 500));
        Check("plays when left alone, with breaks", s.Contains(Act.play) && s.Contains(Act.sit) && !s.Contains(Act.sleep)); Go(25, f, (t, i) => At(500, 500)); Check("sleeps after playing", f.anim.act == Act.sleep);
        f = Left(Plaything.fish); Check("plays nothing while you type", !Go(60, f, (t, i) => { var m = At(500, 500); m.typed = i % 60 == 0; return m; }).Contains(Act.play));
        {
            // Auto-transparent / semi-transparent states suppress ALL idle actions (sit, sleep, sing, stretch, play, toy chase)
            var fs = Fresh(); fs.toy = Plaything.carrot;
            var actsSup = Go(45, fs, (t, i) => { var m = At(500, 500); m.suppressIdle = true; m.tossedToy = new P2(700, 500); return m; });
            var ft = Fresh(); ft.toy = Plaything.carrot;
            var actsTxt = Go(45, ft, (t, i) => { var m = At(500, 500); m.cursorKind = CursorKind.text; m.tossedToy = new P2(700, 500); return m; });
            var fx = Fresh(); fx.toy = Plaything.carrot;
            var actsCross = Go(45, fx, (t, i) => { var m = At(500, 500); m.cursorKind = CursorKind.cross; m.tossedToy = new P2(700, 500); return m; });
            bool noIdle(HashSet<Act> hs) => !hs.Contains(Act.sit) && !hs.Contains(Act.sleep) && !hs.Contains(Act.sing) && !hs.Contains(Act.stretch) && !hs.Contains(Act.play);
            Check("translucent and typing states suppress all idle actions and toy chasing", noIdle(actsSup) && noIdle(actsTxt) && noIdle(actsCross) && !fs.chasingToy && !ft.chasingToy && !fx.chasingToy);
        }
        foreach (var toy in Toys.Real)
        {
            f = Left(toy); Go(18, f, (t, i) => At(500, 500)); Check("plays with " + toy, f.anim.act == Act.play && f.anim.toy == toy && f.anim.toyShow > 0.95f);
            float jump = 0, body = 0; var old = toy.At(0).p; for (int i = 1; i < 3000; i++) { var here = toy.At(i / 120f).p; jump = Math.Max(jump, (here - old).Length); old = here; }
            var a = new Animator { toys = toy }; a.play(Act.play); for (int i = 0; i < 1500; i++) { a.step(1 / 60f); body = new[] { body, a.pose.head.Length, a.pose.fl.Length, a.pose.hl.Length }.Max(); }
            Check(toy + " moves smoothly", jump < 5 && body < 95, jump + " " + body);
            Go(0.1, f, (t, i) => At(560, 500)); Check("drops the " + toy + " when the mouse moves", f.anim.act != Act.play); Go(0.4, f, (t, i) => At(560, 500)); Check("and it is gone", f.anim.toyShow < 0.02f);
        }
        Check("eight real toys including carrot, originium, orundum and sanity", Toys.Real.Length == 8 && Toys.Real.Contains(Plaything.carrot) && Toys.Real.Contains(Plaything.originium) && Toys.Real.Contains(Plaything.orundum) && Toys.Real.Contains(Plaything.sanity), Toys.Real.Length);
        Check("side button X1 purrs", Does(0.15, Act.purr, (i, b) => b.m.x1Clicks = i == 2 ? 1 : 0));
        Check("side button X2 talks", Does(0.15, Act.meow, (i, b) => b.m.x2Clicks = i == 2 ? 1 : 0));
        {
            var fText = Fresh(); Go(0.8, fText, (t, i) => { var m = At(500, 500); m.cursorKind = CursorKind.text; return m; });
            var fCust = Fresh(); Go(0.8, fCust, (t, i) => { var m = At(500, 500); m.cursorKind = CursorKind.custom; return m; });
            Check("CursorKind.text and custom shrink cleanly", fText.shrink < 0.78 && fText.shrink > 0.70 && fCust.shrink < 0.82 && fCust.shrink > 0.74, $"text={fText.shrink:0.00}, custom={fCust.shrink:0.00}");
        }
        {
            var fToy = Fresh(); var toyPos = new P2(660, 500); bool sawChase = false, sawBat = false;
            for (int i = 0; i < 360; i++)
            {
                var m = At(500, 500); m.tossedToy = toyPos;
                fToy.step(1 / 60.0, m);
                if (fToy.chasingToy) sawChase = true;
                if (fToy.battedToy != null) { sawBat = true; break; }
            }
            var mMove = At(580, 500); mMove.tossedToy = toyPos;
            for (int i = 0; i < 6; i++) fToy.step(1 / 60.0, mMove);
            Check("chases tossed toy when idle, bats it, and cancels on mouse move", sawChase && sawBat && !fToy.chasingToy, $"chase={sawChase}, bat={sawBat}, stillChasing={fToy.chasingToy}");
        }
        {
            var fRet = Fresh(); var farToy = new P2(980, 500);
            for (int i = 0; i < 360; i++)
            {
                var m = At(500, 500); m.tossedToy = farToy;
                fRet.step(1 / 60.0, m);
                if (fRet.chasingToy && M.hypot(fRet.pos.x - 500, fRet.pos.y - 500) > 260) break;
            }
            bool wasChasing = fRet.chasingToy;
            var retMouse = new P2(460, 540);
            bool sawSprint = false, sawRun = false, exitedChase = true; double maxStep = 0;
            for (int i = 0; i < 18; i++)
            {
                var prev = fRet.pos; var m = At(retMouse.x, retMouse.y); m.tossedToy = farToy;
                fRet.step(1 / 60.0, m);
                maxStep = Math.Max(maxStep, M.hypot(fRet.pos.x - prev.x, fRet.pos.y - prev.y));
                if (fRet.anim.sprinting) sawSprint = true;
                if (fRet.anim.act == Act.run) sawRun = true;
                if (fRet.chasingToy) exitedChase = false;
            }
            Go(1.1, fRet, (t, i) => { var m = At(retMouse.x, retMouse.y); m.tossedToy = farToy; return m; });
            double retGap = fRet.gap;
            Go(0.8, fRet, (t, i) => { var m = At(retMouse.x, retMouse.y); m.tossedToy = farToy; return m; });
            Check("moving mouse during toy chase triggers dizzy-style sprint return", wasChasing && exitedChase && sawSprint && sawRun && maxStep > 5 && maxStep < 25 && retGap < 45 && fRet.anim.act == Act.idle, $"chase={wasChasing}, sprint={sawSprint}, run={sawRun}, maxStep={maxStep:0.0}, gap={retGap:0.0}, act={fRet.anim.act}");
        }
        {
            // Toy chase with random burst rest still allows idle sleep eventually instead of kicking nonstop forever
            var fIdleToy = Fresh(); var nearToy = new P2(640, 500); bool sawBat = false;
            var actsWithToy = Go(55, fIdleToy, (t, i) => { var m = At(500, 500); m.tossedToy = nearToy; if (fIdleToy.battedToy != null) sawBat = true; return m; });
            Check("randomized desktop toy chase still allows sit and sleep between bursts", sawBat && actsWithToy.Contains(Act.sit) && actsWithToy.Contains(Act.sleep), $"bat={sawBat}, act={fIdleToy.anim.act}");
        }
        {
            var allToss = (TossKind[])Enum.GetValues(typeof(TossKind));
            var arena = new ToyArena();
            bool arenaOk = allToss.Length == 8 && arena.Count == 0;
            foreach (var tk in allToss) arenaOk &= arena.TryToggle(tk) && arena.Has(tk);
            arenaOk &= arena.Count == 8;
            arenaOk &= !arena.TryToggle(TossKind.originium) && !arena.Has(TossKind.originium) && arena.Count == 7;
            arena.Clear();
            arenaOk &= arena.Count == 0 && !arena.Has(TossKind.carrot);
            Check("ToyArena enforces max 1 per TossKind across all 8 types", arenaOk, allToss.Length);

            double x1 = 100, y1 = 100, vx1 = 220, vy1 = 0;
            double x2 = 120, y2 = 100, vx2 = -180, vy2 = 0;
            bool hit = ToyArena.ResolveCollision(ref x1, ref y1, ref vx1, ref vy1, false, ref x2, ref y2, ref vx2, ref vy2, false, 17, 1.0);
            double sep = M.hypot(x2 - x1, y2 - y1);
            bool colOk = hit && sep >= 33.9 && vx1 < 0 && vx2 > 0 && !double.IsNaN(x1) && !double.IsNaN(vx1) && !double.IsNaN(x2) && !double.IsNaN(vx2);
            Check("ToyArena.ResolveCollision separates overlap and bounces elastically without NaN", colOk, $"sep={sep:0.0}, vx1={vx1:0}, vx2={vx2:0}");

            var cands1 = new[] { (TossKind.carrot, new P2(540, 500), 0.0), (TossKind.originium, new P2(650, 500), 0.0) };
            bool p1 = ToyArena.PickNextTarget(new P2(500, 500), cands1, 10.0, out var k1Pick, out _);
            var cands2 = new[] { (TossKind.carrot, new P2(540, 500), 13.2), (TossKind.originium, new P2(650, 500), 0.0) };
            bool p2 = ToyArena.PickNextTarget(new P2(500, 500), cands2, 10.0, out var k2Pick, out _);
            Check("ToyArena.PickNextTarget round-robins to next ready toy after cooldown", p1 && k1Pick == TossKind.carrot && p2 && k2Pick == TossKind.originium, $"{k1Pick}->{k2Pick}");
        }
        f = Left(Plaything.none); Check("no toy, no play", !Go(39, f, (t, i) => At(500, 500)).Contains(Act.play)); f = Left(Plaything.any); Go(18, f, (t, i) => At(500, 500)); Check("surprise picks a real toy", Toys.Real.Contains(f.anim.toy) && f.anim.act == Act.play);
        Check("one sound per click", Cues(1, (t, i) => Still500((n, b) => b.m.leftClicks = n == 2 ? 1 : 0, i)).SequenceEqual(new[] { Act.leftPaw })); Check("one sound per scroll", Cues(1, (t, i) => Still500((n, b) => b.m.scroll = 4, i)).SequenceEqual(new[] { Act.roll }));
        Check("one sound per volume change", Cues(1, (t, i) => Still500((n, b) => b.m.volume = n == 1 ? 0.5f : (float?)null, i)).SequenceEqual(new[] { Act.meow }));
        Check("hard shake sounds once", Cues(1.6, (t, i) => At(500 + 150 * Math.Sin(t * 2 * Math.PI * 4), 500)).SequenceEqual(new[] { Act.fall })); Check("moving and resting are silent", Cues(60, (t, i) => At(500 + Math.Min(400, 300 * t), 500)).Count == 0);
        var broken = Sounds.Broken(); Check("every sound is there", broken.Length == 0, string.Join(" ", broken));
        f = Fresh(); Go(0.6, f, (t, i) => At(900, 500)); Go(1.5, f, (t, i) => At(900, 500)); Check("turns back to face you", M.abs(M.wrapAngle(f.anim.heading + 0.8f)) < 0.1f, f.anim.heading);
        var fHigh = Fresh(); fHigh.shakeSensitivity = 2.0; var sHigh = Go(1.6, fHigh, (t, i) => At(500 + 100 * Math.Sin(t * 2 * Math.PI * 3.5), 500));
        var fLow = Fresh(); fLow.shakeSensitivity = 0.5; var sLow = Go(1.6, fLow, (t, i) => At(500 + 100 * Math.Sin(t * 2 * Math.PI * 3.5), 500));
        Check("shake sensitivity scales dizzy threshold", sHigh.Contains(Act.fall) && !sLow.Contains(Act.fall), $"high={sHigh.Contains(Act.fall)}, low={sLow.Contains(Act.fall)}");
        bool hkOk = HotkeyParser.TryParse("Ctrl+Alt+Shift+C", out int m1, out int k1, out string n1) && m1 == (1 | 2 | 4) && k1 == 'C' && n1 == "Ctrl+Alt+Shift+C"
            && HotkeyParser.TryParse("Ctrl+F9", out int m2, out int k2, out string n2) && m2 == 2 && k2 == 0x78 && HotkeyParser.Format(m2, k2) == n2
            && !HotkeyParser.TryParse("C", out _, out _, out _) && !HotkeyParser.TryParse("", out _, out _, out _);
        Check("hotkey parser validates and formats shortcuts", hkOk);
        bool cursorsOk = true;
        foreach (var ds in new[] { "rhodes", "dot", "none" })
        {
            var hc = SystemPointer.Make(ds, 1.0);
            if (hc == IntPtr.Zero) cursorsOk = false; else Native.DestroyIcon(hc);
        }
        Check("rhodes/dot/none cursor handles generate cleanly", cursorsOk);
        bool all15Ok = SystemPointer.AllIds.Length == 15;
        foreach (var mode in new[] { "allTheme", "allMinimal", "arrowOnly" })
            foreach (uint cid in SystemPointer.AllIds)
            {
                var hc = SystemPointer.MakeFor(cid, mode, "rhodes", 1.0);
                if (hc == IntPtr.Zero) all15Ok = false; else Native.DestroyIcon(hc);
            }
        Check("all 15 OCR cursors build cleanly across 3 takeover modes", all15Ok, SystemPointer.AllIds.Length);
        bool clsOk = SystemPointer.Classify(SystemPointer.HandleFor(32512)) == CursorKind.normal
            && SystemPointer.Classify(SystemPointer.HandleFor(32649)) == CursorKind.hand
            && SystemPointer.Classify(SystemPointer.HandleFor(32513)) == CursorKind.text
            && SystemPointer.Classify(SystemPointer.HandleFor(32514)) == CursorKind.busy
            && SystemPointer.Classify(SystemPointer.HandleFor(32650)) == CursorKind.busy
            && SystemPointer.Classify(SystemPointer.HandleFor(32644)) == CursorKind.resize
            && SystemPointer.Classify(SystemPointer.HandleFor(32648)) == CursorKind.no
            && SystemPointer.Classify(SystemPointer.HandleFor(32515)) == CursorKind.cross
            && SystemPointer.Classify(SystemPointer.HandleFor(32651)) == CursorKind.help
            && SystemPointer.Classify((IntPtr)0x1234567) == CursorKind.custom;
        Check("SystemPointer.Classify maps OCR handles and unknown custom handles", clsOk);
        var amiya = Style.Builtins[0];
        Check("13 built-in styles starting with Amiya", Style.Builtins.Length == 13 && amiya.id == "amiya" && amiya.animal == Animal.fatBunny && amiya.skin == BunnySkin.rhodes && amiya.mouthItem == MouthItem.carrot, Style.Builtins.Length);
        bool amiyaRigOk = true; int minPrims = 999, maxPrims = 0;
        for (int k = 0; k < 8; k++)
        {
            var animA = new Animator { heading = k * M.PI / 4, animal = amiya.animal }; animA.play(Act.idle); animA.seek(0.2f);
            var rf = Rig.Build(animA.pose, amiya, animA.heading, animA.eyes, -1, 0.2f, 1, animA);
            minPrims = Math.Min(minPrims, rf.prims.Count); maxPrims = Math.Max(maxPrims, rf.prims.Count);
            if (rf.prims.Count < 10 || rf.prims.Count > 100 || float.IsNaN(rf.head.x) || float.IsNaN(rf.head.y)) amiyaRigOk = false;
            foreach (var p in rf.prims)
                if (float.IsNaN(p.a.x) || float.IsNaN(p.a.y) || float.IsNaN(p.a.z) || float.IsNaN(p.a.w) || float.IsNaN(p.b.x) || float.IsNaN(p.b.y) || float.IsNaN(p.b.z) || float.IsNaN(p.b.w) || float.IsInfinity(p.a.x) || float.IsInfinity(p.b.x)) amiyaRigOk = false;
        }
        Check("Amiya 3D SDF rig valid across 8 angles", amiyaRigOk, $"{minPrims}..{maxPrims} prims");
        var sOrig = amiya.Copy(); sOrig.mouthItem = MouthItem.originium;
        var sOru = amiya.Copy(); sOru.mouthItem = MouthItem.orundum;
        var sSan = amiya.Copy(); sSan.mouthItem = MouthItem.sanity;
        var sEmpty = amiya.Copy(); sEmpty.mouthItem = MouthItem.none;
        var sBare = amiya.Copy(); sBare.skin = BunnySkin.bare;
        int PrimCount(Style st) { var an = new Animator { heading = -1.95f, animal = st.animal }; an.play(Act.idle); an.seek(0.2f); var rf = Rig.Build(an.pose, st, an.heading, an.eyes, -1, 0.2f, 1, an); bool valid = rf.prims.Count >= 10 && rf.prims.Count <= 100 && rf.prims.All(p => !float.IsNaN(p.a.x) && !float.IsNaN(p.b.x) && !float.IsNaN(p.a.w)); return valid ? rf.prims.Count : -1; }
        int pcRhodes = PrimCount(amiya), pcOrig = PrimCount(sOrig), pcOru = PrimCount(sOru), pcSan = PrimCount(sSan), pcEmpty = PrimCount(sEmpty), pcBare = PrimCount(sBare);
        Check("Fat Bunny skins and mouth items build valid SDF rigs", pcRhodes > 0 && pcOrig > 0 && pcOru > 0 && pcSan > 0 && pcEmpty > 0 && pcBare > 0 && pcBare < pcRhodes, $"rhodes={pcRhodes}, orig={pcOrig}, oru={pcOru}, san={pcSan}, empty={pcEmpty}, bare={pcBare}");
        int OpaquePx(Bitmap bmp) { int c = 0; for (int y = 0; y < bmp.Height; y += 2) for (int x = 0; x < bmp.Width; x += 2) if (bmp.GetPixel(x, y).A > 128) c++; return c; }
        int DiffPx(Bitmap aBmp, Bitmap bBmp) { int d = 0; for (int y = 0; y < aBmp.Height; y += 2) for (int x = 0; x < aBmp.Width; x += 2) { var ca = aBmp.GetPixel(x, y); var cb = bBmp.GetPixel(x, y); if (Math.Abs(ca.A - cb.A) + Math.Abs(ca.R - cb.R) + Math.Abs(ca.G - cb.G) + Math.Abs(ca.B - cb.B) > 28) d++; } return d; }
        int opaque = 0, dOrig = 0, dEmpty = 0, dBare = 0;
        using (var bCar = Still.Image(amiya, Act.idle, 0.2f, -1.95f, scale: 1))
        using (var bOrig = Still.Image(sOrig, Act.idle, 0.2f, -1.95f, scale: 1))
        using (var bOru = Still.Image(sOru, Act.idle, 0.2f, -1.95f, scale: 1))
        using (var bSan = Still.Image(sSan, Act.idle, 0.2f, -1.95f, scale: 1))
        using (var bEmpty = Still.Image(sEmpty, Act.idle, 0.2f, -1.95f, scale: 1))
        using (var bBare = Still.Image(sBare, Act.idle, 0.2f, -1.95f, scale: 1))
        using (var bBoth = Still.Image(amiya, Act.bothPaws, 0.45f, -1.95f, scale: 1))
        using (var bBareBack = Still.Image(sBare, Act.idle, 0.2f, 0.85f, scale: 1))
        {
            opaque = OpaquePx(bCar); dOrig = DiffPx(bCar, bOrig); dEmpty = DiffPx(bCar, bEmpty); dBare = DiffPx(bCar, bBare);
            int dOruCar = DiffPx(bOru, bCar), dOruOrig = DiffPx(bOru, bOrig), dOruEmpty = DiffPx(bOru, bEmpty);
            int dSanCar = DiffPx(bSan, bCar), dSanOrig = DiffPx(bSan, bOrig), dSanEmpty = DiffPx(bSan, bEmpty), dOruSan = DiffPx(bOru, bSan);
            int dBoth = DiffPx(bCar, bBoth), opBoth = OpaquePx(bBoth), opBareBack = OpaquePx(bBareBack);
            Check("Amiya renders non-empty pixels on D3D11", opaque > 400, $"{opaque} sampled opaque px");
            Check("Fat Bunny skins and mouth items render distinctly on D3D11",
                OpaquePx(bOrig) > 400 && OpaquePx(bOru) > 400 && OpaquePx(bSan) > 400 && OpaquePx(bEmpty) > 400 && OpaquePx(bBare) > 400
                && dOrig > 25 && dEmpty > 25 && dBare > 150
                && dOruCar > 25 && dOruOrig > 25 && dOruEmpty > 25
                && dSanCar > 25 && dSanOrig > 25 && dSanEmpty > 25 && dOruSan > 25,
                $"orig={dOrig}, empty={dEmpty}, bare={dBare}, oru({dOruCar}/{dOruOrig}/{dOruEmpty}), san({dSanCar}/{dSanOrig}/{dSanEmpty}), oruVsSan={dOruSan}");
            Check("Fat Bunny bothPaws giant Originite and bare 3/4 back render cleanly", opBoth > 400 && dBoth > 120 && opBareBack > 400, $"bothOp={opBoth}, bothDiff={dBoth}, bareBackOp={opBareBack}");
        }
        var rtOru = Style.FromJson(JsonCompat.DeserializeDict(JsonCompat.Serialize(sOru.ToJson())));
        var rtSan = Style.FromJson(JsonCompat.DeserializeDict(JsonCompat.Serialize(sSan.ToJson())));
        Check("MouthItem.orundum and sanity survive JSON round-trip", rtOru.mouthItem == MouthItem.orundum && rtOru.Key == sOru.Key && rtSan.mouthItem == MouthItem.sanity && rtSan.Key == sSan.Key);
        bool bareBackRigOk = true;
        foreach (float ang in new[] { 0.85f, 2.25f, M.PI / 2 })
        {
            var an = new Animator { heading = ang, animal = Animal.fatBunny }; an.play(Act.idle); an.seek(0.2f);
            var rf = Rig.Build(an.pose, sBare, an.heading, an.eyes, -1, 0.2f, 1, an);
            if (rf.prims.Count < 10 || rf.prims.Any(p => float.IsNaN(p.a.x) || float.IsNaN(p.b.x) || float.IsNaN(p.a.w) || float.IsInfinity(p.a.x))) bareBackRigOk = false;
        }
        Check("Fat Bunny bare 3/4 back SDF rig has zero NaN", bareBackRigOk);
        using (var bOru = new Bitmap(96, 96, PixelFormat.Format32bppPArgb))
        using (var bSan = new Bitmap(96, 96, PixelFormat.Format32bppPArgb))
        {
            using (var g = Graphics.FromImage(bOru)) { Effects.Setup(g, 96, 2f); Toys.DrawOrundum(g, 24, 24, 1.0f, 0.25f, 0.6f); }
            using (var g = Graphics.FromImage(bSan)) { Effects.Setup(g, 96, 2f); Toys.DrawSanityPotion(g, 24, 24, 1.0f, 0.25f, 0.6f); }
            int opO = OpaquePx(bOru), opS = OpaquePx(bSan), dOS = DiffPx(bOru, bSan);
            Check("DrawOrundum and DrawSanityPotion render non-empty distinct 3D art", opO > 120 && opS > 120 && dOS > 100, $"oru={opO}, san={opS}, diff={dOS}");
        }
        {
            var allToss = (TossKind[])Enum.GetValues(typeof(TossKind));
            bool tossDrawOk = allToss.Length == 8;
            foreach (var tk in allToss)
            {
                using (var bmp = new Bitmap(96, 96, PixelFormat.Format32bppPArgb))
                {
                    using (var g = Graphics.FromImage(bmp)) { Effects.Setup(g, 96, 1.25f); Toys.DrawTossItem(g, tk, 38f, 38f, 1.44f, 0.35f, 0.5f, true); }
                    if (OpaquePx(bmp) < 80) tossDrawOk = false;
                }
            }
            Check("all 8 TossKind items render non-empty via Toys.DrawTossItem", tossDrawOk, allToss.Length);
        }
        using (var o0 = new Bitmap(96, 96, PixelFormat.Format32bppPArgb))
        using (var o1 = new Bitmap(96, 96, PixelFormat.Format32bppPArgb))
        using (var mFront = Still.Image(sOrig, Act.idle, 0.2f, -1.65f, scale: 1))
        using (var m34 = Still.Image(sOrig, Act.idle, 0.2f, -2.25f, scale: 1))
        {
            using (var g = Graphics.FromImage(o0)) { Effects.Setup(g, 96, 2f); Toys.DrawOriginium(g, 24, 24, 1.0f, 0f, 0f); }
            using (var g = Graphics.FromImage(o1)) { Effects.Setup(g, 96, 2f); Toys.DrawOriginium(g, 24, 24, 1.0f, 1.1f, 0.9f); }
            int op0 = OpaquePx(o0), op1 = OpaquePx(o1), dRot = DiffPx(o0, o1);
            Check("true 3D DrawOriginium rotates distinctly and mouth originium renders front & 3/4", op0 > 120 && op1 > 120 && dRot > 60 && OpaquePx(mFront) > 400 && OpaquePx(m34) > 400, $"op0={op0}, op1={op1}, dRot={dRot}");
        }
        Bitmap RenderEgg(EggDrop drop)
        {
            var an = new Animator { heading = -1.95f, animal = Animal.fatBunny, eggDrop = drop };
            an.play(Act.bothPaws); an.seek(0.45f);
            using (var surf = new Surface(240, 220)) { Still.Live(surf, an, amiya, 1f); Native.GdiFlush(); return new Bitmap(surf.bmp); }
        }
        using (var eOrig = RenderEgg(EggDrop.originium))
        using (var eOru = RenderEgg(EggDrop.orundum))
        using (var eSan = RenderEgg(EggDrop.sanity))
        {
            int d1 = DiffPx(eOrig, eOru), d2 = DiffPx(eOrig, eSan), d3 = DiffPx(eOru, eSan);
            bool randOk = Enumerable.Range(0, 30).All(_ => Animator.ResolveEggDrop(EggDrop.random) != EggDrop.random);
            Check("all 3 EggDrop giant drops render non-empty and distinct", randOk && OpaquePx(eOrig) > 400 && OpaquePx(eOru) > 400 && OpaquePx(eSan) > 400 && d1 > 80 && d2 > 80 && d3 > 80, $"d1={d1}, d2={d2}, d3={d3}");
        }
        {
            int allocBefore = Renderer.Shared.TargetAllocations;
            var animPool = new Animator { heading = -1.95f, animal = Animal.fatBunny }; animPool.play(Act.idle); animPool.seek(0.2f);
            var rfPool = Rig.Build(animPool.pose, amiya, animPool.heading, animPool.eyes, -1, 0.2f, 1, animPool);
            foreach (var (pw, ph) in new[] { (240, 220), (220, 200), (190, 174), (156, 143) })
                using (var sf = new Surface(256, 256)) Renderer.Shared.Draw(rfPool, sf, pw / 240f, 0, 0, pw, ph);
            int allocDelta = Renderer.Shared.TargetAllocations - allocBefore;
            Check("Renderer 64px bucket pool minimizes allocations during shrink", allocDelta <= 2, $"delta={allocDelta}");
        }
        int lost = 0, surpriseFat = 0;
        for (int i = 0; i < 200; i++)
        {
            var r = Style.Surprise();
            if (r.animal == Animal.fatBunny) surpriseFat++;
            if (Style.FromJson(JsonCompat.DeserializeDict(JsonCompat.Serialize(r.ToJson()))).Key != r.Key) lost++;
        }
        Check("styles survive saving", lost == 0, lost);
        Check("Style.Surprise never produces fatBunny", surpriseFat == 0, surpriseFat);
        var mac = Style.FromJson(JsonCompat.DeserializeDict("{\"id\":\"X\",\"name\":\"From a Mac\",\"animal\":\"fox\",\"pattern\":2,\"accessory\":\"bow\",\"fluff\":2.4000000953674316,\"nose\":true,\"emoji\":\"\U0001F438\"}")); Check("opens a style made on a Mac", mac.animal == Animal.fox && mac.pattern == Pattern.tuxedo && mac.accessory == Accessory.bow && mac.nose);
        var legacy = Style.FromJson(JsonCompat.DeserializeDict("{\"id\":\"LEGACY\",\"name\":\"Old Amiya\",\"animal\":\"amiya\"}")); Check("legacy amiya JSON migrates to fatBunny", legacy.animal == Animal.fatBunny && legacy.skin == BunnySkin.rhodes && legacy.mouthItem == MouthItem.carrot);
        var a1 = new Model();
        Check("V4 default settings and Rhodes click marker", a1.set.toy == "carrot" && a1.set.dotStyle == "rhodes" && a1.EffectiveDotStyle == "rhodes" && a1.set.hideFromCapture && a1.set.occasionalBubbles && a1.set.shakeSensitivity == 1.0 && a1.set.hotkey == "Ctrl+Alt+Shift+C");
        Check("V6 defaults and pausedApps whitelist matching", a1.EffectiveTakeover == "allTheme" && a1.EffectiveEggDrop == EggDrop.originium && a1.set.fpsCap == 0 && a1.set.batterySaver && a1.IsPausedApp("mstsc") && a1.IsPausedApp("ToDesk.exe") && a1.IsPausedApp("PHOTOSHOP") && !a1.IsPausedApp("notepad"));
        a1.set.sounds = false; a1.set.soundVolume = 0.3; a1.set.shakeSensitivity = 1.5; a1.set.hideFromCapture = false; a1.set.dotStyle = "dot"; a1.set.cursorTakeover = "allMinimal"; a1.set.eggDrop = "orundum"; a1.set.fpsCap = 60; a1.set.batterySaver = false; a1.set.pausedApps = "OBS64;blender.exe"; a1.Select("marmalade"); a1.Edit(x => x.fur = "3366FF"); a1.Edit(x => x.name = "Blue"); Check("editing a built-in makes one copy", a1.custom.Count == 1 && a1.Current.name == "Blue" && Style.Builtins.First(x => x.id == "marmalade").fur == "F08C2E");
        a1.Save(); var b1 = new Model(); Check("settings and styles survive a restart", b1.custom.Count == 1 && b1.Current.Key == a1.Current.Key && !b1.set.sounds && b1.set.soundVolume == 0.3 && b1.set.shakeSensitivity == 1.5 && !b1.set.hideFromCapture && b1.EffectiveDotStyle == "dot" && b1.EffectiveTakeover == "allMinimal" && b1.EffectiveEggDrop == EggDrop.orundum && b1.set.fpsCap == 60 && !b1.set.batterySaver && b1.IsPausedApp("obs64") && b1.IsPausedApp("Blender") && !b1.IsPausedApp("mstsc"));
        {
            string goodWav = Path.Combine(Store.Folder, "test-good.wav"), badWav = Path.Combine(Store.Folder, "test-bad.wav");
            WriteTestWav(goodWav, 2400); File.WriteAllText(badWav, "NOT_A_WAV_FILE");
            bool vGood = Sounds.ValidateWav(goodWav, out _), vBad = Sounds.ValidateWav(badWav, out var badErr);
            Check("Sounds.ValidateWav accepts valid 16-bit PCM WAV and rejects invalid files", vGood && !vBad && !string.IsNullOrEmpty(badErr));
            bool used = b1.UseVoice(goodWav, out _); string vf = b1.Current.voiceFile;
            b1.Save(); var bVoice = new Model();
            bool persisted = used && !string.IsNullOrEmpty(vf) && bVoice.Current.voiceFile == vf;
            var brokenVoice = bVoice.Current.Copy(); brokenVoice.voiceFile = "nonexistent-voice.wav";
            Sounds.Play(Act.meow, brokenVoice, 0);
            b1.ClearVoice();
            Check("Model.UseVoice persists custom wav, ClearVoice resets, missing wav falls back safely", persisted && b1.Current.voiceFile == null);
        }
        b1.set.showDot = false; Check("showDot off resolves EffectiveDotStyle to none", b1.EffectiveDotStyle == "none"); b1.set.showDot = true; b1.set.dotStyle = "rhodes"; b1.set.cursorTakeover = "allTheme"; b1.set.eggDrop = "originium"; b1.set.fpsCap = 0; b1.set.batterySaver = true; b1.set.pausedApps = Model.DefaultPausedApps; b1.Remove(b1.Current); Check("delete falls back to Amiya", b1.custom.Count == 0 && b1.Current.id == "amiya");
        b1.Remove(Style.Builtins[0]); Check("builtin Amiya cannot be deleted", b1.Current.id == "amiya" && b1.All.Any(x => x.id == "amiya") && Style.Builtins[0].id == "amiya");
        b1.Duplicate(); string dupId = b1.Current.id; Check("user copy of Amiya can be deleted", dupId != "amiya" && b1.custom.Count == 1); b1.Remove(b1.Current); Check("deleting user copy restores builtin Amiya", b1.custom.Count == 0 && b1.Current.id == "amiya"); b1.Save();
        var en = Lang.English.texts; var ids = Lang.All.Where(l => l.file == null).Select(l => l.id).ToArray(); Check("ships five languages", new[] { "en", "zh-Hans", "fr", "ja", "es" }.All(ids.Contains), string.Join(" ", ids));
        foreach (var l in Lang.All.Where(l => l.file == null && l.id != "en")) { var gone = en.Keys.Where(k => Language.Base(k) == k && !l.texts.ContainsKey(k)).ToArray(); Check(l.code + " is complete", gone.Length == 0, string.Join(" ", gone)); }
        var need = Enum.GetNames(typeof(Act)).Select(x => "move." + x).Concat(Enum.GetNames(typeof(Plaything)).Select(x => "toy." + x)).Concat(Enum.GetNames(typeof(Animal)).Select(x => "animal." + x)).Concat(Enum.GetNames(typeof(BunnySkin)).Select(x => "skin." + x)).Concat(Enum.GetNames(typeof(MouthItem)).Select(x => "mouth." + x)).Concat(Enum.GetNames(typeof(EggDrop)).Select(x => "egg." + x)).Concat(Enum.GetNames(typeof(Pattern)).Select(x => "pattern." + x)).Concat(Enum.GetNames(typeof(Accessory)).Select(x => "wear." + x)).Concat(Style.Builtins.Select(x => "style." + x.id)).Where(k => !en.ContainsKey(k)).ToArray(); Check("every move and style has a text", need.Length == 0, string.Join(" ", need));
        Lang.Use("zh-Hans"); Check("Fat Bunny multi-quotes loaded", amiya.MultiQuotes().Length >= 4, amiya.MultiQuotes().Length);
        Lang.Use("en"); Check("English stays as it was", Style.Builtins.All(x => x.Title == x.name && x.Says == x.word) && Lang.L("menu.off") == "Turn off" && Lang.L("cursor.login") == "Open when I sign in");
        string Finds(params string[] w) => Lang.Match(w)?.id;
        Check("follows the computer", Finds("fr-CA") == "fr" && Finds("zh-CN") == "zh-Hans" && Finds("es-MX") == "es" && Finds("ja") == "ja" && Finds("xx", "ja-JP") == "ja" && Finds("en-GB", "fr") == "en" && Finds("") == null); Check("Traditional Chinese readers don't get Simplified", Finds("zh-Hant-TW") == null && Finds("zh-HK") == null);
        Lang.Use("fr"); var bear = Style.Builtins.First(x => x.id == "bear"); var own = bear.Copy(); string was = own.Title; own.id = "X"; own.word = "Hello"; Check("built-in styles are translated, own names and words are not", was == "Ours" && own.Title == "Bear" && own.Says == "Hello" && bear.Says == "GROAR !");
        Check("a copy of a copy keeps its name", Model.CopyName("Ours") == "Ours à moi" && Model.CopyName("Ours à moi") == "Ours à moi"); Check("fills in words", Lang.L("delete.ask", "name", "{name} $1") == "Supprimer « {name} $1 » ?");
        Language Read(string t) { try { return new Language(t, "t", null, en); } catch (Language.Problem) { return null; } }
        var bits = Read("{\"language\":\"Test\",\"code\":\"xx\",\"texts\":{\"tab.style\":\"Look\",\"delete.ask\":\"Gone?\",\"nonsense\":\"x\",\"tab.cursor\":5,\"edit.nose\":\" \"}}"); Check("keeps only the good lines of a file", bits != null && bits.texts.Count == 1 && bits.texts["tab.style"] == "Look");
        Check("refuses broken files", Read("{") == null && Read("[]") == null && Read("{\"texts\":{\"tab.style\":\"x\"}}") == null && Read("{\"language\":\"A\",\"texts\":{}}") == null); Check("the file to translate opens again", Read(Lang.Template())?.texts.Count == en.Count && Lang.Template().Contains("My language"));
        string mineFile = Path.Combine(Store.Folder, "in.txt"); File.WriteAllText(mineFile, "{\"language\":\"Nederlands\",\"code\":\"nl\",\"author\":\"../../An na\",\"texts\":{\"tab.style\":\"Stijl\"}}"); var nl = Lang.Add(mineFile); int had = Lang.All.Count; Lang.Add(mineFile);
        b1.Speak(nl.id); Check("somebody's own language works", Lang.L("tab.style") == "Stijl" && Lang.L("tab.cursor") == "Cursor" && Finds("nl-BE") == nl.id, nl.id); Check("its file stays in its folder", Path.GetFullPath(Path.GetDirectoryName(nl.file)) == Path.GetFullPath(Lang.Folder)); Check("adding it again replaces it", Lang.All.Count == had);
        b1.Save(); Lang.Use("en"); var again = new Model(); Check("the language is remembered", again.set.language == nl.id && Lang.Now.id == nl.id); Lang.Remove(nl); again.Speak(""); Check("a language can be removed", Lang.All.Count == had - 1 && Lang.Now.file == null); again.Speak("en"); again.Save();
        b1.AtLogin = true; bool on = b1.AtLogin; b1.AtLogin = false; Check("opens at sign-in, and can be turned off", on && !b1.AtLogin);
        var logDir = Path.GetDirectoryName(Path.GetFullPath(path)); if (!string.IsNullOrEmpty(logDir)) Directory.CreateDirectory(logDir);
        File.WriteAllText(path, log.ToString()); return ok;
    }
    sealed class Box { public MouseSample m; }
    static void WriteTestWav(string path, int sampleCount)
    {
        using (var w = new BinaryWriter(File.Create(path)))
        {
            int dataSize = sampleCount * 2;
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + dataSize); w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((ushort)1); w.Write((ushort)1); w.Write(24000u); w.Write(48000u); w.Write((ushort)2); w.Write((ushort)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(dataSize);
            for (int i = 0; i < sampleCount; i++) w.Write((short)(Math.Sin(i * 0.12) * 8000));
        }
    }

    static void Shot(string path) { var b = System.Windows.Forms.Screen.PrimaryScreen.Bounds; using (var i = new Bitmap(b.Width, b.Height)) { using (var g = Graphics.FromImage(i)) g.CopyFromScreen(b.X, b.Y, 0, 0, b.Size); i.Save(path, ImageFormat.Png); } }

    /// Puts the real overlay on the real screen, first with a scripted pointer, then with simulated mouse input.
    public static bool Screen(string dir)
    {
        Directory.CreateDirectory(dir);
        var area = System.Windows.Forms.Screen.PrimaryScreen.Bounds; double cx = area.Width / 2.0, cy = -area.Height / 2.0; var seen = new HashSet<Act>(); int n = 0, frames = 0; double next = 0; var end = new ManualResetEvent(false);
        var model = new Model(); model.set.sounds = false; model.Select("amiya");
        var o = new Overlay(model) { done = () => end.Set() };
        o.script = t =>
        {
            var m = At(cx, cy);
            if (t < 1.5) m.p = new P2(cx + 300 * Math.Cos(t * 3), cy + 160 * Math.Sin(t * 3));
            else if (t < 3) m.leftClicks = t > 2.2 && !seen.Contains(Act.leftPaw) ? 1 : 0;
            else if (t < 4) m.scroll = 5;
            else if (t < 5.5) m.volume = t > 4.4 && !seen.Contains(Act.meow) ? 0.8f : (float?)null;
            else if (t < 7) m.p = new P2(cx + 160 * Math.Sin(t * 25), cy);
            else if (t > 10) return null;
            return m;
        };
        o.watch = (t, s, f) => { frames++; seen.Add(f.anim.act); if (t > next) { next = t + 0.5; s.bmp.Save(Path.Combine(dir, $"frame{++n:00}.png"), ImageFormat.Png); } };
        var w = System.Diagnostics.Stopwatch.StartNew(); o.Start(); Thread.Sleep(4800); Shot(Path.Combine(dir, "screen.png")); end.WaitOne(20000); double secs = w.Elapsed.TotalSeconds; o.Stop();
        Check("the cat runs on screen", o.failed == null && frames > 50, $"{frames} frames in {secs:0.0} s, software drawing: {Renderer.Shared.Software} {o.failed}");
        foreach (var a in new[] { Act.run, Act.leftPaw, Act.roll, Act.meow, Act.fall }) Check("shows " + a, seen.Contains(a));

        // Real input, sent through Windows itself
        long arrow = SystemPointer.Fingerprint(); seen.Clear(); o = new Overlay(model); o.watch = (t, s, f) => { lock (seen) seen.Add(f.anim.act); };
        o.Start(); Thread.Sleep(1500); long dot = SystemPointer.Fingerprint(); Check("the arrow turns into a dot", dot != arrow);
        void Send(int x, int y, int data, int flags) => Native.SendInput(1, new[] { new Native.MOUSEINPUT { dx = x, dy = y, data = data, flags = flags } }, System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.MOUSEINPUT)));
        void Move(double x, double y) => Send((int)(x * 65535), (int)(y * 65535), 0, 0x8001);
        bool Saw(Act a) { lock (seen) return seen.Contains(a); }
        for (int i = 0; i < 40; i++) { Move(0.3 + i * 0.01, 0.5); Thread.Sleep(15); } Thread.Sleep(900); Native.GetCursorPos(out var at); Check("simulated mouse moves the pointer", Math.Abs(at.x - 0.69 * area.Width) < 5, at.x); Check("follows the real pointer", Saw(Act.run) || Saw(Act.walk)); double S = Native.Scale(at);
        Check("stands at the real pointer", M.hypot(o.follower.pos.x - at.x / S, o.follower.pos.y + at.y / S) < 45, $"{o.follower.pos.x:0},{o.follower.pos.y:0} pointer {at.x},{at.y}"); Shot(Path.Combine(dir, "live.png"));
        Send(0, 0, 0, 0x8); Send(0, 0, 0, 0x10); Thread.Sleep(600); Check("hears a right click", Saw(Act.rightPaw));
        for (int i = 0; i < 6; i++) { Send(0, 0, -120, 0x800); Thread.Sleep(60); } Thread.Sleep(300); Check("hears scrolling", Saw(Act.roll));
        o.ToggleYarn(); Thread.Sleep(500); Check("throws the yarn", o.HasYarn && o.failed == null); Shot(Path.Combine(dir, "yarn.png")); o.ToggleYarn(); Thread.Sleep(300); Check("puts the yarn away", !o.HasYarn);
        model.set.hidePointer = false; Thread.Sleep(500); Check("shows the arrow when asked", SystemPointer.Fingerprint() == arrow); model.set.hidePointer = true; Thread.Sleep(500);
        // Typing hides everything, but clicks in an administrator program must not be mistaken for typing.
        void Key() { foreach (int up in new[] { 0, 2 }) Native.SendInput(1, new[] { new Native.MOUSEINPUT { type = (IntPtr)1, dx = 0x10, dy = up } }, System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.MOUSEINPUT))); }
        bool Soon(Func<bool> f) => SpinWait.SpinUntil(() => { Thread.Sleep(30); return f(); }, 3000);
        Check("asks Windows what it may hear", Reach.Now() == Hearing.all, Reach.Now());
        Key(); Check("typing hides the dot", Soon(() => SystemPointer.Fingerprint() != dot && SystemPointer.Fingerprint() != arrow));
        o.hearing = () => Hearing.administrator; Check("the dot is back in an administrator program", Soon(() => SystemPointer.Fingerprint() == dot));
        Key(); Thread.Sleep(700); Check("and stays there", SystemPointer.Fingerprint() == dot);
        o.hearing = () => Hearing.elsewhere; Check("the permission screen gets the normal arrow", Soon(() => SystemPointer.Fingerprint() == arrow));
        o.hearing = () => Hearing.all; Check("and the dot returns after it", Soon(() => SystemPointer.Fingerprint() == dot));
        o.Stop(); Check("gives the arrow back", SystemPointer.Fingerprint() == arrow); Check("no errors", o.failed == null, o.failed);
        File.WriteAllText(Path.Combine(dir, "screen.txt"), log.ToString()); return ok;
    }

    /// If a test gets stuck, writes down what every step was doing instead of just timing out.
    static string step = "start";
    static void Watch(string file, int seconds)
    {
        new Thread(() =>
        {
            Thread.Sleep(seconds * 1000);
            File.WriteAllText(file, log + "FAIL stuck at " + step + "\n"); Environment.Exit(4);
        }) { IsBackground = true }.Start();
    }

    public static bool StudioTest(string dir)
    {
        Directory.CreateDirectory(dir); Watch(Path.Combine(dir, "studio.txt"), 240);
        var app = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown }; var model = new Model(); model.set.sounds = false; model.Select("amiya");
        var s = new Studio(model); s.Show(); Exception bad = null; app.DispatcherUnhandledException += (o, e) => { bad = e.Exception; e.Handled = true; };
        void Wait(double secs) { var f = new DispatcherFrame(); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(secs) }; t.Tick += (o, e) => { t.Stop(); f.Continue = false; }; t.Start(); Dispatcher.PushFrame(f); }
        Wait(1.5); s.Snap(Path.Combine(dir, "studio-style.png")); Shot(Path.Combine(dir, "studio-screen.png"));
        // V5 p3 character isolation & non-deletable builtin Amiya checks
        var amiyaChars = s.CharacterTileNames(); bool amiyaDel = s.DeleteVisible;
        Check("Amiya shows only Fat Bunny character and hides Delete", amiyaChars.Length == 1 && amiyaChars[0].EndsWith(Lang.L("animal.fatBunny")) && !amiyaDel, $"{amiyaChars.Length} tiles, del={amiyaDel}");
        model.Duplicate(); Wait(0.2); bool copyDel = s.DeleteVisible; var copyChars = s.CharacterTileNames();
        Check("Amiya user copy stays locked to Fat Bunny and is deletable", copyChars.Length == 1 && copyChars[0].EndsWith(Lang.L("animal.fatBunny")) && copyDel, $"{copyChars.Length} tiles, del={copyDel}");
        model.Remove(model.Current); Wait(0.2);
        model.Select("midnight"); s.OpenTab(0); Wait(0.3); s.Snap(Path.Combine(dir, "studio-midnight-p3.png"));
        var midChars = s.CharacterTileNames(); bool midDel = s.DeleteVisible;
        Check("Midnight shows 6 non-FatBunny characters and hides Fat Bunny", midChars.Length == 6 && !midChars.Any(c => c.EndsWith(Lang.L("animal.fatBunny"))) && !midDel, $"{midChars.Length} tiles, del={midDel}");
        model.Select("amiya"); s.OpenTab(0); Wait(0.2);
        int steps = 0;
        foreach (var now in s.ClickEverything()) { step = now; Wait(0.06); steps++; if (now == "cursor tab") { Wait(0.4); s.Snap(Path.Combine(dir, "studio-cursor.png")); } if (now == "style Emoji") { Wait(0.4); s.Snap(Path.Combine(dir, "studio-emoji.png")); } if (bad != null) { Check(now, false, bad); break; } }
        Check("every button works", bad == null, steps + " presses");
        foreach (var l in Lang.All)
        {
            step = "language " + l.id; model.Speak(l.id); var on = new[] { "amiya", "fox", "marmalade", "santa", "midnight", "smoke" };
            foreach (var look in new[] { "yarn", "parts" })
            {
                s.Dress(look); for (int i = 0; i < 6; i++) { if (l.id != "en" && i != 5 && (look == "yarn") != (i % 2 == 0)) continue; model.Select(on[i]); s.OpenTab(i); Wait(0.2); s.Snap(Path.Combine(dir, l.id + "-" + look + "-" + i + ".png")); }
                Studio.Snap(s.Languages(), Path.Combine(dir, l.id + "-picker-" + look + ".png"));
            }
            s.Dress("yarn"); model.Select("frog"); s.OpenTab(0); Wait(0.2); s.Snap(Path.Combine(dir, l.id + "-emoji.png"));
            if (l.id == "zh-Hans") { model.Select("midnight"); s.OpenTab(0); Wait(0.2); s.Snap(Path.Combine(dir, "zh-Hans-midnight-0.png")); }
            foreach (var id in new[] { "amiya", "midnight", "bunny" }) using (var i = Still.Image(Style.Builtins.First(x => x.id == id), Act.meow, 0.5f)) i.Save(Path.Combine(dir, l.id + "-says-" + id + ".png"), ImageFormat.Png);
        }
        Check("switches languages while open", bad == null && model.custom.Count == 0, bad); step = "language menu"; var menu = s.Languages(); Check("the picker lists every language", Studio.Count(menu, "language") == Lang.All.Count + 1, Studio.Count(menu, "language")); s.OpenLanguages(true); Wait(0.3); Check("the picker opens", s.LanguagesOpen); Shot(Path.Combine(dir, "picker-screen.png")); s.OpenLanguages(false); Wait(0.3); Check("the picker closes", !s.LanguagesOpen && bad == null, bad); model.Speak("en");
        step = "own styles"; model.Select("fox"); model.Edit(x => x.fur = "3366FF"); model.Add(Style.Surprise()); Wait(0.6); s.Snap(Path.Combine(dir, "studio-own.png"));
        foreach (bool red in new[] { true, false }) { Model.Red = red; Still.AppIcon(Style.Builtins[0], 256).Save(Path.Combine(dir, red ? "icon-yarn.png" : "icon-parts.png")); }
        step = "every setting"; int pressed = 0; foreach (var look in new[] { "parts", "yarn" }) { s.Dress(look); for (int i = 0; i < 6; i++) { pressed += s.ClickForm(i); Wait(0.05); } } Check("every setting moves", pressed > 100 && bad == null, pressed + " " + bad); Check("the design is remembered", model.set.look == "yarn"); s.Snap(Path.Combine(dir, "studio-after.png")); Check("own styles appear", model.custom.Count == 2 && bad == null, bad);
        step = "closing"; s.Close(); Wait(0.2); Check("closes", bad == null, bad); File.WriteAllText(Path.Combine(dir, "studio.txt"), log.ToString()); return ok;
    }
}
