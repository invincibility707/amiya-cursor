using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using static M;

/// What the character plays with when it is left alone. The same as Toys.swift on the Mac.
enum Plaything { none, any, yarn, mouse, feather, fish, carrot, originium }
enum TossKind { carrot, originium, yarn }

struct Spot { public V3 p; public float turn; public bool back; }

static class Toys
{
    public static readonly Plaything[] Real = { Plaything.yarn, Plaything.mouse, Plaything.feather, Plaything.fish, Plaything.carrot, Plaything.originium };
    public static Plaything Read(string s) => Enum.TryParse(s, out Plaything p) && Enum.IsDefined(typeof(Plaything), p) ? p : Plaything.yarn;
    public static Plaything Pick(this Plaything p) => p == Plaything.any ? Real[Math.Min(Real.Length - 1, (int)random(0, Real.Length))] : p == Plaything.none ? Plaything.yarn : p;

    /// One tap of the ball: from which side, how far along, and whether it flies up this time.
    static void Bat(float t, out float side, out float q, out bool high) { float c = t / 0.75f; int n = (int)c; side = n % 2 == 0 ? 1 : -1; q = frac(c); high = n % 5 == 4; }

    /// Where the toy is after `t` seconds of play, in cat space. The cat's pose follows the same clock.
    public static Spot At(this Plaything toy, float t)
    {
        var s = new Spot();
        switch (toy)
        {
            case Plaything.mouse:
            {
                float u = t % 5.6f, g = 2 * PI * smooth(u / 2.8f);
                s.p = new V3(48 + 7 * sin(2 * g), 22 * sin(g), 5); s.back = u < 2.8f && cos(g) < 0;
                if (u > 3.1f && u < 4.6f) { s.p.y = sin(t * 42) * 0.7f; s.turn = sin(t * 31) * 0.05f; }
                break;
            }
            case Plaything.feather:
                s.p = new V3(37 + 3 * sin(t * 2.3f), 15 * sin(t * 1.9f), 47 + 9 * sin(t * 3.1f)); s.turn = 0.45f * sin(t * 1.9f + 1.2f) + 0.12f * sin(t * 9); break;
            case Plaything.fish:
            {
                float u = t % 6.4f; V3 floor = new V3(42, 0, 6), held = new V3(-1, 0, 53);
                if (u < 2.1f) { float q = frac(u / 0.7f), hop = 4 * q * (1 - q); s.p = floor + new V3(0, 0, 13 * hop); s.turn = sin(q * 2 * PI) * 0.5f; }
                else if (u < 5.4f) { float k = smooth((u - 2.1f) / 0.4f); s.p = V3.Mix(floor, held, k) + new V3(0, sin(t * 15) * 0.8f * k, sin(t * 15) * 1.2f * k + 10 * sin(k * PI)); s.turn = k * (0.25f + sin(t * 15) * 0.09f); }
                else { float k = smooth((u - 5.4f) / 0.5f); s.p = V3.Mix(held, floor, k) + new V3(0, 0, 10 * sin(k * PI)); s.turn = (1 - k) * 0.25f; }
                break;
            }
            case Plaything.carrot:
            {
                float u = t % 5.2f; V3 floor = new V3(44, 0, 7.5f), nibble = new V3(31, 0, 26);
                if (u < 2.2f)
                {
                    float c = u / 2.2f, hop = abs(sin(c * 3 * PI));
                    s.p = new V3(44 + 4 * sin(c * 2 * PI), 14 * sin(c * 2 * PI), 7.5f + 9.5f * hop);
                    s.turn = -s.p.y * 0.07f + 0.22f * sin(c * 6 * PI);
                }
                else if (u < 2.6f)
                {
                    float k = smooth((u - 2.2f) / 0.4f);
                    s.p = V3.Mix(floor, nibble, k) + new V3(0, 0, 8 * sin(k * PI));
                    s.turn = k * 0.35f;
                }
                else if (u < 4.7f)
                {
                    float env = sin((u - 2.6f) / 2.1f * PI), chomp = sin(t * 20) * env;
                    s.p = nibble + new V3(chomp * 1.1f, sin(t * 10) * 1.4f * env, abs(chomp) * 1.5f);
                    s.turn = 0.35f + chomp * 0.14f;
                }
                else
                {
                    float k = smooth((u - 4.7f) / 0.5f);
                    s.p = V3.Mix(nibble, floor, k) + new V3(0, 0, 9 * sin(k * PI));
                    s.turn = (1 - k) * 0.35f;
                }
                break;
            }
            case Plaything.originium:
            {
                float u = t % 4.8f, w = 2 * PI * u / 4.8f;
                float pulse = 0.5f - 0.5f * cos(w * 2);
                s.p = new V3(47.5f + 3.5f * sin(w), 14 * sin(w), 16 + 14 * pulse + 2.2f * sin(w * 3));
                s.turn = 0.30f * sin(w * 2) + 0.14f * sin(t * 5.2f);
                break;
            }
            default:
            {
                Bat(t, out float a, out float q, out bool high); float e = 1 - (1 - q) * (1 - q);
                s.p = new V3(42, a * 12 * (1 - 2 * e), 8.5f + (high ? 34 : 4) * 4 * q * (1 - q)); s.turn = -s.p.y / 8.5f; break;
            }
        }
        return s;
    }

    /// The pose that goes with the toy.
    public static void Pose(this Plaything toy, ref Pose p, float t)
    {
        float y = toy.At(t).p.y, z = toy.At(t).p.z;
        p.tailBase = new V3(-13, 0, -4); p.tailUp = 0.35f; p.tailCurl = 0.1f; p.tailSide = sin(t * 5) * 0.6f; p.tailSideCurl = sin(t * 5 - 0.9f) * 0.12f;
        switch (toy)
        {
            case Plaything.mouse:
            {
                float u = t % 5.6f; p.tailBase = new V3(-11, 0, 5); p.tailUp = 1;
                if (u < 2.8f)           // low in front, back end wiggling
                {
                    float w = u > 1.7f ? 1 : 0.3f;
                    p.hip = new V3(-15, sin(t * 17) * 2.6f * w, 33); p.chest = new V3(9, 0, 20); p.head = new V3(20, y * 0.22f, 35); p.headPitch = -0.12f; p.headYaw = y * 0.034f;
                    p.fl = new V3(25, 6, 5); p.fr = new V3(25, -6, 5); p.tailSide = sin(t * 9) * 0.5f;
                }
                else if (u < 3.1f)      // jump
                {
                    p.lift = 15 * sin((u - 2.8f) / 0.3f * PI); p.squash = 0.07f;
                    p.hip = new V3(-10, 0, 35); p.chest = new V3(15, 0, 33); p.head = new V3(28, 0, 49); p.headPitch = -0.25f; p.fl = new V3(36, 6, 20); p.fr = new V3(36, -6, 20);
                }
                else if (u < 4.6f)      // got it
                {
                    float b = sin(t * 12) * 1.3f;
                    p.hip = new V3(-13, 0, 36); p.chest = new V3(15, 0, 21); p.head = new V3(25, 0, 38 + b); p.headPitch = -0.3f + b * 0.04f; p.headRoll = sin(t * 6) * 0.12f;
                    p.fl = new V3(42, 6, 7); p.fr = new V3(42, -6, 7); p.squash = u < 3.25f ? -0.1f : 0; p.tailSide = sin(t * 11) * 0.5f;
                }
                else { p.hip = new V3(-14, 0, 28); p.chest = new V3(6, 0, 29); p.head = new V3(17, 0, 51); p.headRoll = 0.2f; p.headPitch = -0.1f; p.fl = new V3(24, 7, 5); p.fr = new V3(20, -7, 5); }
                break;
            }
            case Plaything.feather:
            {
                float c = t / 0.7f, q = frac(c); bool jump = (int)c % 4 == 3, left = y > 0;
                p.hip = new V3(-9, 0, 18); p.chest = new V3(3, 0, 38); p.head = new V3(9, y * 0.18f, 63); p.hipR = 18; p.chestR = 14;
                p.fl = new V3(13, 6, 5); p.fr = new V3(13, -6, 5); p.hl = new V3(3, 11, 5); p.hr = new V3(3, -11, 5); p.headYaw = y * 0.03f; p.headPitch = 0.1f + (z - 47) * 0.02f; p.headRoll = y * 0.01f;
                if (jump && q < 0.6f) { float k = sin(q / 0.6f * PI); p.lift = 9 * k; p.hip.z += 8 * k; p.squash = 0.06f * k; p.fl = new V3(31, y + 5, z - 8); p.fr = new V3(31, y - 5, z - 8); }
                else { var to = q < 0.45f ? new V3(30, y, z - 6 + 6 * cos(q / 0.45f * PI)) : new V3(23, left ? 8 : -8, 27); if (left) p.fl = to; else p.fr = to; }
                break;
            }
            case Plaything.fish:
            {
                float u = t % 6.4f;
                if (u < 2.1f)
                {
                    float q = frac(u / 0.7f); bool left = (int)(u / 0.7f) % 2 == 0;
                    Crouch(ref p); p.head.z += (z - 6) * 0.35f; p.headPitch = -0.3f + (z - 6) * 0.025f;
                    var paw = q < 0.25f ? new V3(38, left ? 3 : -3, 9) : new V3(28, left ? 7 : -7, 5 + 14 * smooth((q - 0.6f) / 0.3f)); if (left) p.fl = paw; else p.fr = paw;
                }
                else if (u < 5.4f)      // on its back, hugging and kicking
                {
                    float k = sin(t * 15) * 6;
                    p.rollX = PI * 0.92f; p.lift = 2; p.hip = new V3(-16, 0, 33); p.chest = new V3(12, 0, 34); p.head = new V3(31, 0, 33); p.headPitch = -0.6f; p.headYaw = 0.3f;
                    p.fl = new V3(13, 9, -4); p.fr = new V3(13, -9, -4); p.hl = new V3(-15 + k, 7, -2); p.hr = new V3(-15 - k, -7, -2); p.tailUp = 0; p.tailCurl = 0.03f; p.tailBase = new V3(-13, 0, 0);
                }
                else Crouch(ref p);
                break;
            }
            case Plaything.carrot:
            {
                float u = t % 5.2f;
                if (u < 2.2f)
                {
                    Crouch(ref p); p.head.y = y * 0.28f; p.headYaw = y * 0.034f; p.headRoll = -y * 0.01f;
                    p.head.z += (z - 7.5f) * 0.28f; p.headPitch = -0.24f + (z - 7.5f) * 0.02f;
                    bool left = y >= 0; var tap = new V3(34, left ? 6 : -6, 10 + max(0, sin(t * 9)) * 7);
                    if (left) p.fl = tap; else p.fr = tap;
                }
                else if (u < 4.7f)
                {
                    float chomp = sin(t * 20);
                    p.hip = new V3(-10, 0, 18); p.chest = new V3(5, 0, 32); p.head = new V3(17, sin(t * 10) * 1.2f, 49 + chomp * 1.5f);
                    p.hipR = 18; p.chestR = 14; p.headPitch = -0.32f + chomp * 0.06f; p.headRoll = sin(t * 10) * 0.09f;
                    p.fl = new V3(30, 6.5f, 22 + chomp * 1.2f); p.fr = new V3(30, -6.5f, 22 - chomp * 1.2f);
                    p.hl = new V3(0, 11, 5); p.hr = new V3(0, -11, 5);
                    p.mouth = 0.25f + 0.35f * abs(chomp); p.squash = chomp * 0.032f; p.tailSide = sin(t * 11) * 0.55f;
                }
                else Crouch(ref p);
                break;
            }
            case Plaything.originium:
            {
                float u = t % 4.8f;
                Crouch(ref p);
                p.head.y = y * 0.26f; p.headYaw = y * 0.032f; p.headRoll = -y * 0.011f;
                p.head.z += (z - 15) * 0.25f; p.headPitch = -0.16f + (z - 15) * 0.024f;
                p.tailSide = sin(t * 8) * 0.55f;
                if (u > 0.55f && u < 1.55f)
                {
                    float k = sin((u - 0.55f) * PI);
                    p.fl = new V3(22 + 14 * k, 7 + y * 0.35f * k, 8 + (z - 12) * 0.72f * k);
                    p.squash = 0.04f * k;
                }
                else if (u > 2.95f && u < 3.95f)
                {
                    float k = sin((u - 2.95f) * PI);
                    p.fr = new V3(22 + 14 * k, -7 + y * 0.35f * k, 8 + (z - 12) * 0.72f * k);
                    p.squash = 0.04f * k;
                }
                break;
            }
            default:
            {
                Bat(t, out float a, out float q, out bool high);
                Crouch(ref p); p.head.y = y * 0.3f; p.headYaw = y * 0.035f; p.headRoll = -y * 0.008f;
                if (high) { p.head.z += (z - 8) * 0.3f; p.headPitch += (z - 8) * 0.022f; }
                V3 hit = new V3(36, a * (12 - 10 * min(1, q / 0.25f)), 11), wait = new V3(30, -a * 13, 7 + 11 * smooth((q - 0.45f) / 0.3f));
                if (q < 0.35f) { if (a > 0) p.fl = hit; else p.fr = hit; }
                if (q > 0.45f) { if (a > 0) p.fr = wait; else p.fl = wait; }
                break;
            }
        }
    }
    static void Crouch(ref Pose p)
    {
        p.hip = new V3(-11, 0, 18); p.chest = new V3(6, 0, 30); p.head = new V3(17, 0, 50); p.hipR = 18; p.chestR = 14; p.headPitch = -0.22f;
        p.fl = new V3(19, 7, 5); p.fr = new V3(19, -7, 5); p.hl = new V3(-1, 11, 5); p.hr = new V3(-1, -11, 5);
    }
    public static bool Happy(this Plaything toy, float t) =>
        toy == Plaything.mouse ? t % 5.6f > 3.2f && t % 5.6f < 4.6f :
        toy == Plaything.fish ? t % 6.4f > 2.6f && t % 6.4f < 5.3f :
        toy == Plaything.carrot ? t % 5.2f > 2.7f && t % 5.2f < 4.6f :
        toy == Plaything.originium && ((t % 4.8f > 1.0f && t % 4.8f < 1.8f) || (t % 4.8f > 3.4f && t % 4.8f < 4.2f));

    // ---- drawings. Canvas units, y up.
    public static void Draw(Graphics g, Animator a)
    {
        var s = a.toy.At(a.toyTime); float h = a.heading, k = a.toyShow;
        PointF On(V3 v) => new PointF(120 + v.x * cos(h) - v.y * sin(h), 58 + (v.x * sin(h) + v.y * cos(h)) * 0.42f + v.z * 0.9075f);
        PointF p = On(s.p), low = On(new V3(s.p.x, s.p.y, 0)); float far = max(0.4f, 1 - s.p.z / 90), w = a.toy == Plaything.fish || a.toy == Plaything.carrot ? 26 : 20;
        using (var b = new SolidBrush(Color.FromArgb((int)(clamp01(0.15f * k * far) * 255), 0, 0, 0))) g.FillEllipse(b, low.X - w / 2 * far + 2, low.Y - 4, w * far, 6.5f * far);
        if (a.toy == Plaything.feather)     // the string goes up and fades
        {
            var top = new PointF(120 + (p.X - 120) * 0.45f, Rig.CanvasH - 4); PointF Q(float q) => new PointF(p.X + (top.X - p.X) * q * q, p.Y + (top.Y - p.Y) * q);
            for (int i = 0; i < 14; i++) using (var n = Round(Color.FromArgb((int)(clamp01((1 - i / 14f) * 0.9f * k) * 255), Style.Rgb("8A6A5A")), 1.3f)) g.DrawLine(n, Q(i / 14f), Q((i + 1) / 14f));
        }
        if (k < 0.02f) return;
        var st = g.Save(); g.TranslateTransform(p.X, p.Y); g.ScaleTransform(k * (s.back ? -1 : 1), k); g.RotateTransform(s.turn * (cos(h) <= 0 ? -1 : 1) * 57.29578f); a.toy.Paint(g, a.toyTime); g.Restore(st);
    }
    static Pen Round(Color c, float w) => new Pen(c, w) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    static PointF P(float x, float y) => new PointF(x, y);
    static GraphicsPath Oval(float x, float y, float rx, float ry) { var p = new GraphicsPath(); p.AddEllipse(x - rx, y - ry, 2 * rx, 2 * ry); return p; }
    static void Bow(GraphicsPath p, PointF a, PointF b, PointF c) => p.AddBezier(a, P(a.X + (b.X - a.X) * 2 / 3, a.Y + (b.Y - a.Y) * 2 / 3), P(c.X + (b.X - c.X) * 2 / 3, c.Y + (b.Y - c.Y) * 2 / 3), c);
    static GraphicsPath Arc(PointF a, PointF b, PointF c) { var p = new GraphicsPath(); Bow(p, a, b, c); return p; }
    static GraphicsPath Curve(PointF a, PointF b, PointF c, PointF d) { var p = new GraphicsPath(); p.AddBezier(a, b, c, d); return p; }

    /// Crisp plump leafy orange carrot centered at (x, y) in y-up coordinates (~28 units wide at scale 1).
    public static void DrawCarrot(Graphics g, float x, float y, float scale, float angleRad)
    {
        var st = g.Save();
        g.TranslateTransform(x, y); g.RotateTransform(angleRad * 57.29578f); g.ScaleTransform(scale, scale);
        var all = new List<GraphicsPath>(); GraphicsPath Keep(GraphicsPath p) { all.Add(p); return p; }

        var leafTop = Keep(new GraphicsPath());
        leafTop.AddBezier(P(7.0f, 1.8f), P(9.2f, 8.2f), P(13.6f, 9.6f), P(14.0f, 5.2f));
        leafTop.AddBezier(P(14.0f, 5.2f), P(13.5f, 3.0f), P(10.0f, 1.8f), P(7.0f, 1.8f));
        leafTop.CloseFigure();

        var leafMid = Keep(new GraphicsPath());
        leafMid.AddBezier(P(7.4f, 0.2f), P(12.2f, 4.4f), P(16.2f, 2.2f), P(15.2f, -1.6f));
        leafMid.AddBezier(P(15.2f, -1.6f), P(13.8f, -3.4f), P(10.0f, -1.8f), P(7.4f, 0.2f));
        leafMid.CloseFigure();

        var leafBot = Keep(new GraphicsPath());
        leafBot.AddBezier(P(6.8f, -1.6f), P(11.0f, -2.8f), P(13.4f, -7.2f), P(10.0f, -8.2f));
        leafBot.AddBezier(P(10.0f, -8.2f), P(7.4f, -8.2f), P(6.5f, -4.4f), P(6.8f, -1.6f));
        leafBot.CloseFigure();

        var body = Keep(new GraphicsPath());
        body.AddBezier(P(-13.8f, -0.8f), P(-9.5f, 4.8f), P(2.0f, 8.8f), P(7.2f, 4.4f));
        body.AddBezier(P(7.2f, 4.4f), P(9.2f, 1.8f), P(8.8f, -3.4f), P(6.2f, -5.6f));
        body.AddBezier(P(6.2f, -5.6f), P(0.8f, -8.4f), P(-9.5f, -4.6f), P(-13.8f, -0.8f));
        body.CloseFigure();

        using (var halo = Round(Style.Rgb("FAFAF7"), 3.6f))
            foreach (var p in new[] { leafTop, leafBot, leafMid, body }) g.DrawPath(halo, p);

        using (var gDark = new SolidBrush(Style.Rgb("3EA344")))
        using (var gBright = new SolidBrush(Style.Rgb("5AC75C")))
        using (var gInk = Round(Style.Rgb("1E4A24"), 1.05f))
        {
            g.FillPath(gDark, leafBot); g.DrawPath(gInk, leafBot);
            g.FillPath(gDark, leafTop); g.DrawPath(gInk, leafTop);
            g.FillPath(gBright, leafMid); g.DrawPath(gInk, leafMid);
        }

        using (var fill = new LinearGradientBrush(P(0, 8), P(0, -8), Style.Rgb("FF9B38"), Style.Rgb("E55F16")))
            g.FillPath(fill, body);

        var clip = g.Save(); g.SetClip(body, CombineMode.Intersect);
        using (var shine = Round(Color.FromArgb(145, 255, 224, 170), 2.1f))
            g.DrawBezier(shine, P(-9.2f, 1.2f), P(-3.5f, 4.4f), P(2.2f, 5.2f), P(5.2f, 3.6f));
        using (var groove = Round(Color.FromArgb(170, 168, 54, 10), 1.15f))
        {
            g.DrawBezier(groove, P(3.0f, 5.0f), P(2.2f, 2.2f), P(2.0f, 0.2f), P(2.6f, -1.6f));
            g.DrawBezier(groove, P(-1.8f, -4.6f), P(-2.2f, -2.0f), P(-2.0f, 0.2f), P(-1.2f, 1.8f));
            g.DrawBezier(groove, P(-6.6f, 2.8f), P(-7.0f, 0.8f), P(-7.0f, -1.0f), P(-6.3f, -2.4f));
        }
        g.Restore(clip);

        using (var ink = Round(Style.Rgb("221A16"), 1.2f)) g.DrawPath(ink, body);
        foreach (var p in all) p.Dispose();
        g.Restore(st);
    }

    /// Faceted PRTS Originite Prime crystal (obsidian hex shell + cool-white top-right bevel + amber core + luminous broken diamond ring + sparkles).
    public static void DrawOriginium(Graphics g, float x, float y, float scale, float angleRad, float time)
    {
        var st = g.Save();
        g.TranslateTransform(x, y); g.RotateTransform(angleRad * 57.29578f); g.ScaleTransform(scale, scale);

        float pulse = 0.88f + 0.12f * sin(time * 4.4f);

        // Outer faceted obsidian crystal polygon (faithful to PRTS icon proportions)
        var outerPts = new[] {
            P(2.8f, 12.6f), P(11.6f, 2.2f), P(9.2f, -9.8f),
            P(-2.4f, -12.6f), P(-11.4f, -3.0f), P(-7.8f, 9.4f)
        };
        var innerPts = new[] {
            P(1.4f, 8.2f), P(7.6f, 1.0f), P(5.8f, -7.2f),
            P(-1.8f, -8.8f), P(-7.6f, -2.2f), P(-5.0f, 6.2f)
        };

        using (var outer = new GraphicsPath())
        using (var inner = new GraphicsPath())
        {
            outer.AddPolygon(outerPts);
            inner.AddPolygon(innerPts);

            // Crisp white sticker halo (matches all other toys on both light & dark desktops)
            using (var halo = Round(Style.Rgb("FAFAF7"), 3.4f)) g.DrawPath(halo, outer);

            // Obsidian dark shell base
            using (var obs = new LinearGradientBrush(P(-10, 12), P(10, -12), Style.Rgb("2D3443"), Style.Rgb("12151C")))
                g.FillPath(obs, outer);

            // Outer faceted bevel planes
            using (var bSlate = new SolidBrush(Style.Rgb("252C3A")))
                g.FillPolygon(bSlate, new[] { outerPts[5], outerPts[0], innerPts[0], innerPts[5] });
            using (var bDeep = new SolidBrush(Style.Rgb("101319")))
                g.FillPolygon(bDeep, new[] { outerPts[1], outerPts[2], innerPts[2], innerPts[1] });
            using (var bRim = new SolidBrush(Style.Rgb("6C3914")))
                g.FillPolygon(bRim, new[] { outerPts[3], outerPts[4], innerPts[4], innerPts[3] });

            // Iconic bright cool-white specular bevel slash on upper-right edge
            using (var spec = new LinearGradientBrush(P(2, 12), P(11, 2), Color.FromArgb(245, 240, 248, 255), Color.FromArgb(215, 165, 186, 204)))
                g.FillPolygon(spec, new[] { outerPts[0], outerPts[1], P(8.0f, 3.8f), P(1.2f, 9.2f) });

            // Translucent warm golden-amber crystalline core
            using (var core = new LinearGradientBrush(P(-6, -8), P(7, 8), Style.Rgb("5E2408"), Style.Rgb("F59D24")))
                g.FillPath(core, inner);

            var clip = g.Save(); g.SetClip(inner, CombineMode.Intersect);
            // Internal glowing amber crystal shards & diagonal striations
            using (var shard1 = new SolidBrush(Color.FromArgb(200, 255, 198, 72)))
                g.FillPolygon(shard1, new[] { P(-1.5f, -5.8f), P(5.2f, -3.5f), P(3.8f, 3.6f), P(-2.2f, 1.5f) });
            using (var shard2 = new SolidBrush(Color.FromArgb(140, 255, 134, 24)))
                g.FillPolygon(shard2, new[] { P(-6.5f, -3.2f), P(1.0f, -8.0f), P(2.5f, -1.0f), P(-4.5f, 3.5f) });
            using (var streak = Round(Color.FromArgb(150, 255, 224, 128), 0.9f))
            {
                g.DrawLine(streak, -4.5f, -5.2f, 4.8f, -1.8f);
                g.DrawLine(streak, -3.2f, -2.5f, 5.2f, 0.8f);
                g.DrawLine(streak, -5.0f, -0.4f, 2.2f, 3.2f);
            }
            using (var darkCut = Round(Color.FromArgb(135, 38, 16, 6), 1.0f))
            {
                g.DrawLine(darkCut, -5.8f, -2.6f, 2.0f, -6.2f);
                g.DrawLine(darkCut, -1.2f, -7.2f, 5.6f, -3.8f);
            }
            g.Restore(clip);

            // Iconic luminous broken diamond ring (◇ with upper-right break + soft amber glow)
            var ringSt = g.Save();
            g.TranslateTransform(1.1f, 3.6f); g.RotateTransform(-28f);
            var ringPts = new[] { P(3.4f, 1.2f), P(3.4f, 3.5f), P(-3.4f, 3.5f), P(-3.4f, -3.5f), P(3.4f, -3.5f), P(3.4f, -1.7f) };
            using (var g1 = Round(Color.FromArgb(Math.Clamp((int)(125 * pulse), 0, 255), 255, 118, 18), 4.0f)) g.DrawLines(g1, ringPts);
            using (var g2 = Round(Color.FromArgb(Math.Clamp((int)(220 * pulse), 0, 255), 255, 186, 64), 2.3f)) g.DrawLines(g2, ringPts);
            using (var g3 = Round(Color.FromArgb(255, 255, 246, 224), 1.25f)) g.DrawLines(g3, ringPts);
            g.Restore(ringSt);

            // Crisp dark ink crystal outline + facet ridge lines
            using (var ridge = Round(Color.FromArgb(115, 255, 214, 145), 0.75f))
            {
                g.DrawLine(ridge, outerPts[0], innerPts[0]);
                g.DrawLine(ridge, outerPts[3], innerPts[3]);
                g.DrawLine(ridge, outerPts[4], innerPts[4]);
            }
            using (var ink = Round(Style.Rgb("151820"), 1.35f)) g.DrawPath(ink, outer);
        }

        // Orbiting amber originium sparkles
        for (int i = 0; i < 3; i++)
        {
            float a = time * 2.4f + i * 2.094f;
            float tw = clamp01(0.5f + 0.5f * sin(time * 6.5f + i * 2.2f));
            float sx = cos(a) * (13.4f + i * 0.8f), sy = sin(a) * (11.8f + (i % 2) * 1.4f);
            float sr = 1.25f + 0.95f * tw;
            using (var sb = new SolidBrush(Color.FromArgb(Math.Clamp((int)(235 * tw), 0, 255), 255, 214, 96)))
                g.FillPolygon(sb, new[] { P(sx, sy + sr * 1.35f), P(sx + sr, sy), P(sx, sy - sr * 1.35f), P(sx - sr, sy) });
        }

        g.Restore(st);
    }

    /// One toy around (0, 0), about 26 units wide.
    public static void Paint(this Plaything toy, Graphics g, float t)
    {
        if (toy == Plaything.carrot) { DrawCarrot(g, 0, 0, 1.0f, 0.22f); return; }
        if (toy == Plaything.originium) { DrawOriginium(g, 0, 0, 1.0f, 0f, t); return; }
        var all = new List<GraphicsPath>(); GraphicsPath Keep(GraphicsPath p) { all.Add(p); return p; }
        void Edge(params GraphicsPath[] l) { using (var n = Round(Style.Rgb("FAFAF7"), 3.6f)) foreach (var p in l) g.DrawPath(n, p); }
        void Fill(GraphicsPath p, string k) { using (var b = new SolidBrush(Style.Rgb(k))) g.FillPath(b, p); using (var n = Round(Color.FromArgb(56, 0, 0, 0), 0.7f)) g.DrawPath(n, p); }
        void Line(GraphicsPath p, string k, float w, float al = 1) { using (var n = Round(Color.FromArgb((int)(al * 255), Style.Rgb(k)), w)) g.DrawPath(n, p); }
        switch (toy)
        {
            case Plaything.mouse:
            {
                float wag = sin(t * 14) * 3, w = 1.2f + abs(cos(t * 9)) * 3.4f;
                var tail = Keep(Curve(P(-10, -2), P(-15, -5), P(-18, 5 - wag), P(-23, 1 + wag))); var body = Keep(new GraphicsPath()); body.AddBezier(P(13, -2), P(8, 11), P(-11, 12), P(-11, -4)); body.AddBezier(P(-11, -4), P(-9, -6), P(10, -6), P(13, -2)); body.CloseFigure();
                var key = Keep(new GraphicsPath()); key.AddLine(-3, 6, -3, 10); key.StartFigure(); key.AddEllipse(-3 - w, 10, w, 4.4f); key.StartFigure(); key.AddEllipse(-3, 10, w, 4.4f); var ear = Keep(Oval(3.5f, 6, 3.6f, 3.8f));
                Edge(tail, body, ear, key); Line(tail, "E58B98", 1.8f); Line(key, "D9A02B", 1.7f); Fill(body, "9AA6B5"); Fill(ear, "B9C3CF"); Fill(Keep(Oval(3.7f, 5.8f, 2, 2.2f)), "F0A9B4"); Fill(Keep(Oval(8, 1.6f, 1.2f, 1.4f)), "1D1D1F"); Fill(Keep(Oval(13, -1.6f, 1.4f, 1.3f)), "E58B98"); break;
            }
            case Plaything.feather:
            {
                float f = sin(t * 11) * 0.06f; var l = new List<GraphicsPath>(); var turns = new[] { -0.62f - f, 0.62f + f, 0 };
                for (int i = 0; i < 3; i++) { float n = i == 2 ? 19 : 15; var p = Keep(new GraphicsPath()); p.AddBezier(P(0, 0), P(-6.5f, -n * 0.35f), P(-4, -n * 0.9f), P(0, -n)); p.AddBezier(P(0, -n), P(4, -n * 0.9f), P(6.5f, -n * 0.35f), P(0, 0)); p.CloseFigure(); using (var m = new Matrix()) { m.Rotate(turns[i] * 57.29578f); p.Transform(m); } l.Add(p); }
                var bead = Keep(Oval(0, 0, 2.8f, 2.8f)); Edge(l.Concat(new[] { bead }).ToArray()); var cols = new[] { "37A6A0", "F0A33A", "E0567A" }; for (int i = 0; i < 3; i++) Fill(l[i], cols[i]);
                foreach (float q in turns) { var p = Keep(new GraphicsPath()); p.AddLine(0, 0, sin(q) * 11, -cos(q) * 11); Line(p, "FFFFFF", 0.9f, 0.7f); } Fill(bead, "7A4B2E"); break;
            }
            case Plaything.fish:
            {
                float w = sin(t * 13) * 2; var fin = Keep(new GraphicsPath()); fin.AddLine(-8, 0, -16.5f, 6.5f + w); Bow(fin, P(-16.5f, 6.5f + w), P(-12.5f, w), P(-16.5f, -6.5f + w)); fin.CloseFigure();
                var body = Keep(new GraphicsPath()); body.AddBezier(P(14, 0), P(8, 10.5f), P(-4, 9), P(-10, 0)); body.AddBezier(P(-10, 0), P(-4, -9), P(8, -10.5f), P(14, 0)); body.CloseFigure();
                Edge(fin, body); Fill(fin, "F08A4B"); Fill(body, "4FA9D8"); foreach (float x in new[] { -4.5f, -0.5f, 3.5f }) Line(Keep(Arc(P(x, 4.6f), P(x + 2.6f, 0), P(x, -4.6f))), "FFFFFF", 1.2f, 0.75f);
                var eye = Keep(new GraphicsPath()); eye.AddLine(7.6f, 3, 10, 0.6f); eye.StartFigure(); eye.AddLine(10, 3, 7.6f, 0.6f); Line(eye, "1D1D1F", 1.1f); break;
            }
            default:
            {
                string k = Model.Accent; var o = Keep(Oval(0, 0, 8.5f, 8.5f)); var end = Keep(Curve(P(6, -6), P(10, -11), P(12, -1), P(17, -5)));
                Edge(o, end); Line(end, k, 1.5f); Fill(o, k); var st = g.Save(); g.SetClip(o, CombineMode.Intersect);
                foreach (var q in new[] { Arc(P(-2, -8), P(-6, -1), P(-1, 8)), Arc(P(2, -8), P(-1, -1), P(4, 7)) }) Line(Keep(q), "000000", 1, 0.25f);
                foreach (var q in new[] { Arc(P(-8, 3), P(1, 8), P(8, 1)), Arc(P(-8, -1), P(1, 4), P(8, -2)), Arc(P(-7, -5), P(1, 0), P(7, -5)) }) Line(Keep(q), "FFFFFF", 1, 0.6f);
                g.Restore(st); break;
            }
        }
        foreach (var p in all) p.Dispose();
    }
    /// For the tiles in the settings.
    public static Bitmap Picture(Plaything toy, int px)
    {
        var b = new Bitmap(px, px, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(b))
        {
            Effects.Setup(g, px, px / 38f);
            if (toy == Plaything.any)
            {
                var sample = new[] { Plaything.carrot, Plaything.originium, Plaything.yarn, Plaything.fish };
                for (int i = 0; i < 4; i++) { var st = g.Save(); g.TranslateTransform(i % 2 == 0 ? 10.3f : 27.7f, i < 2 ? 27.7f : 10.3f); g.ScaleTransform(0.50f, 0.50f); sample[i].Paint(g, 0.3f); g.Restore(st); }
            }
            else if (toy == Plaything.none) using (var n = Round(Color.FromArgb(90, 0, 0, 0), 1.7f)) { g.DrawEllipse(n, 9.9f, 9.9f, 18.2f, 18.2f); g.DrawLine(n, 12.6f, 12.6f, 25.4f, 25.4f); }
            else
            {
                float sc = toy == Plaything.originium || toy == Plaything.carrot ? 0.96f : 1.05f;
                g.TranslateTransform(19 + (toy == Plaything.mouse ? 3 : 0), 19 + (toy == Plaything.feather ? 9 : toy == Plaything.mouse ? -3 : 0));
                g.ScaleTransform(sc, sc); toy.Paint(g, 0.25f);
            }
        }
        return b;
    }
    /// Test sheet: all 6 real toys, played with the real springs, a picture every 0.35 s.
    public static void Sheet(string path)
    {
        const int cw = 200, chh = 184, cols = 18;
        int[] cast = { 1, 2, 9, 5, 0, 0 };
        using (var o = new Bitmap(cw * 9, chh * Real.Length * 2, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(o))
        {
            g.Clear(Style.Rgb("F4F4F2"));
            for (int n = 0; n < Real.Length; n++)
            {
                var s = Style.Builtins[cast[n % cast.Length]];
                var a = new Animator { animal = s.animal, heading = n % 2 == 0 ? -2.35f : -0.8f, toys = Real[n] }; a.play(Act.play);
                for (int k = 0; k < cols; k++) { for (int i = 0; i < 21; i++) a.step(1 / 60f); using (var to = new Surface(cw, chh)) { Still.Live(to, a, s, cw / 240f); Native.GdiFlush(); g.DrawImage(to.bmp, k % 9 * cw, (n * 2 + k / 9) * chh); } }
            }
            o.Save(path, ImageFormat.Png);
        }
    }
}
