using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using static M;

/// What the character plays with when it is left alone. The same as Toys.swift on the Mac, extended for Arknights.
enum Plaything { none, any, yarn, mouse, feather, fish, carrot, originium, orundum, sanity }
enum TossKind { carrot, originium, orundum, sanity, yarn, mouse, feather, fish }

struct Spot { public V3 p; public float turn; public bool back; }

static class Toys
{
    public static readonly Plaything[] Real = {
        Plaything.yarn, Plaything.mouse, Plaything.feather, Plaything.fish,
        Plaything.carrot, Plaything.originium, Plaything.orundum, Plaything.sanity
    };
    public static Plaything Read(string s) => Enum.TryParse(s, out Plaything p) && Enum.IsDefined(typeof(Plaything), p) ? p : Plaything.yarn;
    public static Plaything Pick(this Plaything p) => p == Plaything.any ? Real[Math.Min(Real.Length - 1, (int)random(0, Real.Length))] : p == Plaything.none ? Plaything.yarn : p;

    /// One tap of the ball: from which side, how far along, and whether it flies up this time.
    static void Bat(float t, out float side, out float q, out bool high) { float c = t / 0.75f; int n = (int)c; side = n % 2 == 0 ? 1 : -1; q = frac(c); high = n % 5 == 4; }

    /// Where the toy is after `t` seconds of play, in character space. The pose follows the same clock.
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
            case Plaything.orundum:
            {
                float u = t % 5.0f, w = 2 * PI * u / 5.0f;
                float lift = 0.5f - 0.5f * cos(w * 2);
                s.p = new V3(46.5f + 4.0f * sin(w), 13.5f * sin(w) + 3.5f * sin(w * 2), 16.5f + 13.5f * lift + 1.8f * sin(w * 3));
                s.turn = 0.38f * sin(w) + 0.16f * sin(w * 2);
                break;
            }
            case Plaything.sanity:
            {
                float u = t % 5.4f, w = 2 * PI * u / 5.4f;
                float bounce = 0.5f - 0.5f * cos(w * 2);
                s.p = new V3(44.5f + 4.2f * cos(w), 12.5f * sin(w), 12.5f + 11.5f * bounce + 1.6f * sin(w * 4));
                s.turn = 0.28f * sin(w * 2) + 0.12f * sin(w * 3);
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
            case Plaything.orundum:
            {
                float u = t % 5.0f;
                Crouch(ref p);
                p.head.y = y * 0.25f; p.headYaw = y * 0.030f; p.headRoll = -y * 0.012f;
                p.head.z += (z - 16) * 0.24f; p.headPitch = -0.14f + (z - 16) * 0.022f;
                p.tailSide = sin(t * 9.5f) * 0.62f;
                if (u > 0.7f && u < 1.75f)
                {
                    float k = sin((u - 0.7f) / 1.05f * PI);
                    p.lift = 5.5f * k; p.squash = 0.06f * k;
                    p.fl = new V3(23 + 13 * k, 7.5f + y * 0.25f * k, 8 + (z - 12) * 0.68f * k);
                    p.fr = new V3(21 + 9 * k, -7.5f, 7 + (z - 14) * 0.45f * k);
                }
                else if (u > 3.1f && u < 4.15f)
                {
                    float k = sin((u - 3.1f) / 1.05f * PI);
                    p.lift = 5.5f * k; p.squash = 0.06f * k;
                    p.fr = new V3(23 + 13 * k, -7.5f + y * 0.25f * k, 8 + (z - 12) * 0.68f * k);
                    p.fl = new V3(21 + 9 * k, 7.5f, 7 + (z - 14) * 0.45f * k);
                }
                break;
            }
            case Plaything.sanity:
            {
                float u = t % 5.4f;
                Crouch(ref p);
                p.head.y = y * 0.24f; p.headYaw = y * 0.032f; p.headRoll = sin(t * 7.5f) * 0.09f;
                p.head.z += (z - 12.5f) * 0.24f; p.headPitch = -0.18f + (z - 12.5f) * 0.022f;
                p.tailSide = sin(t * 10.5f) * 0.65f;
                float perk = 0.5f - 0.5f * cos(2 * PI * u / 2.7f);
                p.lift = 4.5f * perk; p.squash = (perk - 0.35f) * 0.08f;
                bool left = sin(2 * PI * u / 5.4f) >= 0;
                V3 reach = new V3(24 + 12 * perk, (left ? 6.5f : -6.5f), 7 + (z - 9) * 0.62f * perk);
                if (left) p.fl = reach; else p.fr = reach;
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
        toy == Plaything.originium ? ((t % 4.8f > 1.0f && t % 4.8f < 1.8f) || (t % 4.8f > 3.4f && t % 4.8f < 4.2f)) :
        toy == Plaything.orundum ? ((t % 5.0f > 0.9f && t % 5.0f < 1.75f) || (t % 5.0f > 3.3f && t % 5.0f < 4.15f)) :
        toy == Plaything.sanity && ((t % 5.4f > 0.9f && t % 5.4f < 1.8f) || (t % 5.4f > 3.6f && t % 5.4f < 4.5f));

    // ---- drawings. Canvas units, y up.
    public static void Draw(Graphics g, Animator a)
    {
        var s = a.toy.At(a.toyTime); float h = a.heading, k = a.toyShow;
        PointF On(V3 v) => new PointF(120 + v.x * cos(h) - v.y * sin(h), 58 + (v.x * sin(h) + v.y * cos(h)) * 0.42f + v.z * 0.9075f);
        PointF p = On(s.p), low = On(new V3(s.p.x, s.p.y, 0)); float far = max(0.4f, 1 - s.p.z / 90), w = a.toy == Plaything.fish || a.toy == Plaything.carrot || a.toy == Plaything.orundum || a.toy == Plaything.sanity ? 26 : 20;
        using (var b = new SolidBrush(Color.FromArgb(Math.Clamp((int)(clamp01(0.15f * k * far) * 255), 0, 255), 0, 0, 0))) g.FillEllipse(b, low.X - w / 2 * far + 2, low.Y - 4, w * far, 6.5f * far);
        if (a.toy == Plaything.feather)     // the string goes up and fades
        {
            var top = new PointF(120 + (p.X - 120) * 0.45f, Rig.CanvasH - 4); PointF Q(float q) => new PointF(p.X + (top.X - p.X) * q * q, p.Y + (top.Y - p.Y) * q);
            for (int i = 0; i < 14; i++) using (var n = Round(Color.FromArgb(Math.Clamp((int)(clamp01((1 - i / 14f) * 0.9f * k) * 255), 0, 255), Style.Rgb("8A6A5A")), 1.3f)) g.DrawLine(n, Q(i / 14f), Q((i + 1) / 14f));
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

    // =========================================================================
    // Zero-dependency 3D Polyhedral Projector (3x3 Euler, Painter's Z-sort, Key+Rim Shading)
    // =========================================================================
    struct Mat3
    {
        public float m00, m01, m02, m10, m11, m12, m20, m21, m22;
        public static Mat3 Euler(float pitch, float yaw, float roll)
        {
            float cx = cos(pitch), sx = sin(pitch), cy = cos(yaw), sy = sin(yaw), cz = cos(roll), sz = sin(roll);
            return new Mat3 {
                m00 = cz * cy - sz * sx * sy, m01 = -sz * cx, m02 = cz * sy + sz * sx * cy,
                m10 = sz * cy + cz * sx * sy, m11 = cz * cx,  m12 = sz * sy - cz * sx * cy,
                m20 = -cx * sy,               m21 = sx,       m22 = cx * cy
            };
        }
        public V3 Mul(V3 v) => new V3(m00 * v.x + m01 * v.y + m02 * v.z, m10 * v.x + m11 * v.y + m12 * v.z, m20 * v.x + m21 * v.y + m22 * v.z);
    }

    sealed class DrawItem
    {
        public float z;
        public PointF[] haloPoly;
        public (PointF a, PointF b, float w)? haloSeg;
        public Action<Graphics> draw;
    }

    static Color Rgba(int a, int r, int g, int b) =>
        Color.FromArgb(Math.Clamp(a, 0, 255), Math.Clamp(r, 0, 255), Math.Clamp(g, 0, 255), Math.Clamp(b, 0, 255));
    static Color Rgba(int a, Color c) => Color.FromArgb(Math.Clamp(a, 0, 255), c.R, c.G, c.B);
    static float Dot3(V3 a, V3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
    static PointF Proj3(V3 v, float camDist = 92f) { float k = camDist / max(26f, camDist - v.z); return new PointF(v.x * k, v.y * k); }

    static Color LitColor(Color baseCol, V3 normal, float ambient = 0.42f, float diffuse = 0.62f, float specPow = 12f, float specAmt = 0.25f, float rimAmt = 0.14f, int alpha = 255)
    {
        V3 key = new V3(-0.42f, 0.66f, 0.62f).Unit;
        V3 half = new V3(-0.24f, 0.38f, 0.89f).Unit;
        float ndl = max(0f, Dot3(normal, key));
        float sp = (float)Math.Pow(max(0f, Dot3(normal, half)), specPow) * specAmt;
        float rim = (float)Math.Pow(1f - clamp01(abs(normal.z)), 2.0) * rimAmt;
        float lum = ambient + diffuse * ndl;
        int r = (int)(baseCol.R * lum + 255 * (sp + rim));
        int g = (int)(baseCol.G * lum + 248 * (sp + rim * 0.92f));
        int b = (int)(baseCol.B * lum + 242 * (sp + rim * 0.85f));
        return Rgba(alpha, r, g, b);
    }

    static void AddPolyFace(List<DrawItem> list, V3[] worldVerts, Color baseCol, Color edgeCol, float edgeW, bool cullBack = true, bool halo = true, float ambient = 0.42f, float diffuse = 0.64f, float specPow = 12f, float specAmt = 0.22f, float rimAmt = 0.12f, float zBias = 0f, int alpha = 255)
    {
        V3 e1 = worldVerts[1] - worldVerts[0], e2 = worldVerts[2] - worldVerts[0];
        V3 nRaw = V3.Cross(e1, e2);
        float nLen = nRaw.Length;
        if (nLen < 1e-5f) return;
        V3 n = nRaw * (1f / nLen);
        if (cullBack && n.z <= -0.04f) return;
        if (n.z < 0) n = n * -1f;
        float zSum = 0;
        var pts = new PointF[worldVerts.Length];
        for (int i = 0; i < worldVerts.Length; i++) { zSum += worldVerts[i].z; pts[i] = Proj3(worldVerts[i]); }
        Color fill = LitColor(baseCol, n, ambient, diffuse, specPow, specAmt, rimAmt, alpha);
        list.Add(new DrawItem {
            z = zSum / worldVerts.Length + zBias,
            haloPoly = halo ? pts : null,
            draw = g => {
                using (var br = new SolidBrush(fill)) g.FillPolygon(br, pts);
                if (edgeW > 0.05f && edgeCol.A > 0) using (var pen = Round(edgeCol, edgeW)) g.DrawPolygon(pen, pts);
            }
        });
    }

    static void AddBox3D(List<DrawItem> list, Mat3 rot, V3 center, float hx, float hy, float hz, Color baseCol, Color edgeCol, float edgeW, bool halo = true, float ambient = 0.40f, float diffuse = 0.64f, float specAmt = 0.18f, float zBias = 0f)
    {
        V3[] v = {
            rot.Mul(new V3(center.x - hx, center.y - hy, center.z - hz)),
            rot.Mul(new V3(center.x + hx, center.y - hy, center.z - hz)),
            rot.Mul(new V3(center.x + hx, center.y + hy, center.z - hz)),
            rot.Mul(new V3(center.x - hx, center.y + hy, center.z - hz)),
            rot.Mul(new V3(center.x - hx, center.y - hy, center.z + hz)),
            rot.Mul(new V3(center.x + hx, center.y - hy, center.z + hz)),
            rot.Mul(new V3(center.x + hx, center.y + hy, center.z + hz)),
            rot.Mul(new V3(center.x - hx, center.y + hy, center.z + hz)),
        };
        int[][] faces = {
            new[] { 4, 5, 6, 7 }, // +Z front
            new[] { 0, 3, 2, 1 }, // -Z back
            new[] { 3, 7, 6, 2 }, // +Y top
            new[] { 0, 1, 5, 4 }, // -Y bottom
            new[] { 1, 2, 6, 5 }, // +X right
            new[] { 0, 4, 7, 3 }, // -X left
        };
        foreach (var f in faces)
            AddPolyFace(list, new[] { v[f[0]], v[f[1]], v[f[2]], v[f[3]] }, baseCol, edgeCol, edgeW, true, halo, ambient, diffuse, 12f, specAmt, 0.12f, zBias);
    }

    static void AddMetalRod3D(List<DrawItem> list, V3 aWorld, V3 bWorld, float width, Color darkCol, Color brightCol, Color inkCol, bool halo = true, float zBias = 0f)
    {
        PointF pa = Proj3(aWorld), pb = Proj3(bWorld);
        float zMid = (aWorld.z + bWorld.z) * 0.5f + zBias;
        float k = 92f / max(26f, 92f - zMid);
        float w = max(1.0f, width * k);
        list.Add(new DrawItem {
            z = zMid,
            haloSeg = halo ? (pa, pb, w + 3.0f) : null,
            draw = g => {
                float dx = pb.X - pa.X, dy = pb.Y - pa.Y, len = max(0.01f, hypot(dx, dy));
                float nx = -dy / len * (w * 0.28f), ny = dx / len * (w * 0.28f);
                using (var outline = Round(inkCol, w + 1.55f)) g.DrawLine(outline, pa, pb);
                using (var basePen = Round(darkCol, w)) g.DrawLine(basePen, pa, pb);
                using (var hiPen = Round(brightCol, max(0.75f, w * 0.42f))) g.DrawLine(hiPen, pa.X + nx, pa.Y + ny, pb.X + nx, pb.Y + ny);
            }
        });
    }

    static void RenderScene3D(Graphics g, List<DrawItem> items, Color? haloColor = null, float haloWidth = 3.4f)
    {
        items.Sort((a, b) => a.z.CompareTo(b.z));
        Color hCol = haloColor ?? Style.Rgb("FAFAF7");
        // Pass 1: Unified crisp outer contour halo (white sticker halo by default, or bold anime black outline for Originite Prime)
        using (var haloPolyPen = Round(hCol, haloWidth))
        {
            foreach (var it in items)
            {
                if (it.haloPoly != null) g.DrawPolygon(haloPolyPen, it.haloPoly);
                if (it.haloSeg.HasValue)
                {
                    var seg = it.haloSeg.Value;
                    using (var sp = Round(hCol, seg.w)) g.DrawLine(sp, seg.a, seg.b);
                }
            }
        }
        // Pass 2: Painter's depth-sorted 3D shaded faces, metallic rods & decals
        foreach (var it in items) it.draw(g);
    }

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

    /// True 3D PRTS 至纯源石 (Originite Prime): plump, chunky 30-facet asymmetric cel-shaded mineral crystal
    /// (Z-depth ~95% of width via thick 7.2-unit equatorial girdle walls + steep front crown & back pavilion;
    /// bold anime black outer contour + solid black ink on all facet junctions; high-contrast obsidian-indigo,
    /// gleaming ice-white upper-right bevel, blazing molten-gold striated window & luminous broken ◇).
    public static void DrawOriginium(Graphics g, float x, float y, float scale, float angleRad, float time)
    {
        if (scale <= 1e-4f || !float.IsFinite(scale)) return;
        if (!float.IsFinite(angleRad)) angleRad = 0f;
        if (!float.IsFinite(time)) time = 0f;

        var st = g.Save();
        g.TranslateTransform(x, y); g.ScaleTransform(scale, scale);

        // Oblique ~20-34 deg 3D hero view balancing bold chunky side/top thickness with iconic PRTS blazing golden window & ◇!
        // Smoothly tumbles full 360 deg on all axes when tossed/rolling.
        float pitch = 0.25f + 0.13f * sin(time * 1.85f) + angleRad * 0.30f;
        float yaw = -0.36f + 0.30f * sin(time * 1.32f) + angleRad * 0.78f;
        float roll = angleRad * 0.40f + 0.05f * sin(time * 1.55f);
        Mat3 rot = Mat3.Euler(pitch, yaw, roll);
        float pulse = 0.90f + 0.10f * sin(time * 4.2f);

        var items = new List<DrawItem>(64);
        Color ink = Style.Rgb("15161D");
        V3 keyDir = new V3(-0.34f, 0.72f, 0.60f).Unit;

        // 22-vertex plump 3D crystal solid (width ~20.6, height ~22.2, depth ~19.6 => 95% depth-to-width ratio, NEVER flat!)
        // 0..5: Front girdle ring (Z=+3.4..+3.9), 6..11: Back girdle ring (Z=-3.4..-3.9),
        // 12..16: Steep raised front crown (Z=+7.8..+9.8), 17..21: Full symmetric back pavilion (Z=-7.8..-9.8)
        V3[] V = {
            // 0..5: Front equatorial girdle (exact PRTS asymmetric gem silhouette!)
            new V3(  2.4f,  11.0f,  3.4f), // 0: GF0 Top crystal peak
            new V3( -6.2f,   8.0f,  3.2f), // 1: GF1 Upper-left shoulder
            new V3(-10.2f,  -0.5f,  3.5f), // 2: GF2 Far-left corner
            new V3( -2.8f, -10.8f,  3.3f), // 3: GF3 Bottom crystal apex
            new V3(  7.5f,  -7.8f,  3.5f), // 4: GF4 Lower-right shoulder
            new V3( 10.4f,   0.6f,  3.8f), // 5: GF5 Far-right peak
            // 6..11: Back equatorial girdle (creates 6 thick ~7.0-unit sculptural 3D side walls!)
            new V3(  2.4f,  11.0f, -3.4f), // 6: GB0
            new V3( -6.2f,   8.0f, -3.2f), // 7: GB1
            new V3(-10.2f,  -0.5f, -3.5f), // 8: GB2
            new V3( -2.8f, -10.8f, -3.3f), // 9: GB3
            new V3(  7.5f,  -7.8f, -3.5f), // 10: GB4
            new V3( 10.4f,   0.6f, -3.8f), // 11: GB5
            // 12..16: Steep raised front crown ridge (bold PRTS molten window proportion + steep 3D gem flanks!)
            new V3( -2.1f,   7.1f,  9.4f), // 12: F0 top-center brow
            new V3(  6.1f,   3.3f,  9.8f), // 13: F1 upper-right ridge
            new V3(  4.5f,  -6.1f,  9.2f), // 14: F2 lower-right window corner
            new V3( -2.9f,  -3.8f,  9.5f), // 15: F3 lower-left window corner
            new V3( -5.9f,   1.6f,  7.8f), // 16: F4 mid-left indigo-obsidian shoulder
            // 17..21: Full plump back pavilion ridge (Z = -7.8..-9.8 -> identical thick 3D body from behind!)
            new V3( -2.1f,   7.1f, -9.4f), // 17: B0
            new V3(  6.1f,   3.3f, -9.8f), // 18: B1
            new V3(  4.5f,  -6.1f, -9.2f), // 19: B2
            new V3( -2.9f,  -3.8f, -9.5f), // 20: B3
            new V3( -5.9f,   1.6f, -7.8f), // 21: B4
        };
        var W = new V3[V.Length];
        for (int i = 0; i < V.Length; i++) W[i] = rot.Mul(V[i]);

        // Role: 0=main molten-gold striated window + ◇, 1=gleaming ice-white upper-right bevel,
        // 2=cool steel-slate upper-right flank, 3=deep obsidian-indigo left/upper flank,
        // 4=warm obsidian-amber lower/right flank, 5=thick equatorial side-wall girdle bevel
        var facets = new (int[] idx, int role, int tag)[] {
            // Front crown (12 sharp cel-shaded crystal facets matching prts_originite_prime.png!)
            (new[] { 12, 15, 14, 13 }, 0,  1),   // Tall tilted blazing golden-amber main window (+Z)
            (new[] {  0, 12, 13 },     1,  0),   // Iconic gleaming ice-white triangular specular bevel!
            (new[] {  0, 13,  5 },     2,  0),   // Far-right upper cool-slate bevel
            (new[] {  0,  1, 12 },     3,  1),   // Top-left dark slate-obsidian slope
            (new[] {  1, 16, 12 },     3,  2),   // Upper-left smoky bronze-obsidian slope
            (new[] { 12, 16, 15 },     4,  1),   // Left-center warm smoky-amber shoulder next to window
            (new[] {  1,  2, 16 },     3,  0),   // Far-left upper obsidian-indigo facet
            (new[] {  2, 15, 16 },     3,  3),   // Mid-left midnight-indigo refracting facet
            (new[] {  2,  3, 15 },     3,  0),   // Lower-left deep obsidian-indigo facet
            (new[] {  3, 14, 15 },     4,  0),   // Bottom-left warm obsidian-amber facet
            (new[] {  3,  4, 14 },     4,  2),   // Bottom-right golden-copper obsidian facet
            (new[] {  4,  5, 13, 14 }, 4,  1),   // Right smoky-obsidian amber side facet
            // Six thick 7.0-unit equatorial side-wall girdle facets (gives unmistakable chunky 3D block thickness!)
            (new[] {  0,  6,  7,  1 }, 5,  0),   // Top-left thick bevel wall
            (new[] {  1,  7,  8,  2 }, 5,  1),   // Upper-left thick obsidian-indigo wall
            (new[] {  2,  8,  9,  3 }, 5,  1),   // Lower-left thick deep obsidian wall
            (new[] {  3,  9, 10,  4 }, 5,  2),   // Bottom thick warm-copper wall
            (new[] {  4, 10, 11,  5 }, 5,  2),   // Lower-right thick obsidian-amber wall
            (new[] {  5, 11,  6,  0 }, 5,  3),   // Upper-right thick gleaming steel-white wall!
            // Back pavilion (12 watertight rear facets — equally plump & detailed on reverse side!)
            (new[] { 17, 18, 19, 20 }, 0, -1),   // Rear main molten-gold window (-Z)
            (new[] {  6, 18, 17 },     1,  0),   // Rear upper-right white bevel
            (new[] {  6, 11, 18 },     2,  0),
            (new[] {  6, 17,  7 },     3,  1),
            (new[] {  7, 17, 21 },     3,  2),
            (new[] { 17, 20, 21 },     4,  1),
            (new[] {  7, 21,  8 },     3,  0),
            (new[] {  8, 21, 20 },     3,  3),
            (new[] {  8, 20,  9 },     3,  0),
            (new[] {  9, 20, 19 },     4,  0),
            (new[] {  9, 19, 10 },     4,  2),
            (new[] { 10, 19, 18, 11 }, 4,  1),
        };

        foreach (var fc in facets)
        {
            int m = fc.idx.Length;
            V3 p0 = W[fc.idx[0]], p1 = W[fc.idx[1]], p2 = W[fc.idx[2]];
            V3 center = default;
            for (int i = 0; i < m; i++) center += W[fc.idx[i]];
            center = center * (1f / m);

            // Guarantee mathematically exact outward normal (polyhedron is star-shaped around origin)
            V3 nRaw = V3.Cross(p1 - p0, p2 - p0);
            float nLen = nRaw.Length;
            if (nLen < 1e-5f) continue;
            if (Dot3(nRaw, center) < 0f) nRaw = nRaw * -1f;
            V3 n = nRaw * (1f / nLen);

            // Cull strictly back-facing opaque solid crystal facets
            if (n.z <= 0.01f) continue;

            var pts = new PointF[m];
            for (int i = 0; i < m; i++) pts[i] = Proj3(W[fc.idx[i]]);
            float zAvg = center.z;
            float diff = clamp01(0.32f + 0.68f * max(0f, Dot3(n, keyDir)));
            float spec = (float)Math.Pow(max(0f, Dot3(n, (keyDir + new V3(0, 0, 1)).Unit)), 12.0);
            int role = fc.role, tag = fc.tag;

            PointF gA = pts[0], gB = pts[m == 4 ? 2 : 1];
            if (hypot(gB.X - gA.X, gB.Y - gA.Y) < 1f) gB = P(gA.X + 4f, gA.Y - 4f);

            if (role == 0)
            {
                // Tall tilted blazing molten-gold crystal main window with internal 3D parallax shards & zebra striations!
                float zSign = tag >= 0 ? 1f : -1f;
                PointF[] shard1 = {
                    Proj3(rot.Mul(new V3(-1.4f, -4.6f, zSign * 7.6f))), Proj3(rot.Mul(new V3( 4.1f, -2.5f, zSign * 8.0f))),
                    Proj3(rot.Mul(new V3( 3.5f,  3.6f, zSign * 8.3f))), Proj3(rot.Mul(new V3(-1.6f,  2.1f, zSign * 7.8f)))
                };
                PointF[] shard2 = {
                    Proj3(rot.Mul(new V3(-2.6f, -3.4f, zSign * 7.2f))), Proj3(rot.Mul(new V3( 2.0f, -5.6f, zSign * 7.6f))),
                    Proj3(rot.Mul(new V3( 2.6f, -0.4f, zSign * 8.0f))), Proj3(rot.Mul(new V3(-2.2f,  2.6f, zSign * 7.4f)))
                };
                PointF[] veins = {
                    Proj3(rot.Mul(new V3(-2.2f, -3.8f, zSign * 8.6f))), Proj3(rot.Mul(new V3(3.8f, -1.6f, zSign * 8.8f))),
                    Proj3(rot.Mul(new V3(-2.0f, -1.4f, zSign * 8.8f))), Proj3(rot.Mul(new V3(4.2f,  0.8f, zSign * 9.0f))),
                    Proj3(rot.Mul(new V3(-1.8f,  1.0f, zSign * 8.7f))), Proj3(rot.Mul(new V3(3.6f,  3.0f, zSign * 9.0f))),
                    Proj3(rot.Mul(new V3(-2.4f, -2.6f, zSign * 8.5f))), Proj3(rot.Mul(new V3(2.8f, -4.8f, zSign * 8.7f))),
                };
                float litBoost = clamp01(0.76f + 0.24f * n.z);

                // Floating luminous broken diamond/square ring (◇) squarely inside upper-center of main crystal face
                const float cR = 0.898794f, sR = -0.438371f; // -26 deg tilt matching prts_originite_prime.png
                V2[] localRing = {
                    new V2(2.45f, 0.90f), new V2(2.45f, 2.55f), new V2(-2.45f, 2.55f),
                    new V2(-2.45f, -2.55f), new V2(2.45f, -2.55f), new V2(2.45f, -1.15f)
                };
                var ringPts = new PointF[localRing.Length];
                for (int i = 0; i < localRing.Length; i++)
                {
                    float rx = localRing[i].x * cR - localRing[i].y * sR + 1.35f;
                    float ry = localRing[i].x * sR + localRing[i].y * cR + 2.45f;
                    ringPts[i] = Proj3(rot.Mul(new V3(rx, ry, zSign * 9.65f)));
                }
                float ringVis = clamp01((n.z - 0.08f) / 0.28f);

                items.Add(new DrawItem {
                    z = zAvg + 0.20f,
                    haloPoly = pts,
                    draw = gg => {
                        using (var gp = new GraphicsPath())
                        {
                            gp.AddPolygon(pts);
                            using (var br = new LinearGradientBrush(pts[1], pts[3], Style.Rgb("441403"), Style.Rgb("FFE87A")))
                            {
                                br.InterpolationColors = new ColorBlend {
                                    Colors = new[] {
                                        Rgba(255, Math.Clamp((int)(72 * litBoost), 0, 255), Math.Clamp((int)(24 * litBoost), 0, 255), 4),
                                        Rgba(255, Math.Clamp((int)(222 * litBoost), 0, 255), Math.Clamp((int)(96 * litBoost), 0, 255), 10),
                                        Rgba(255, Math.Clamp((int)(254 * pulse), 0, 255), Math.Clamp((int)(168 * pulse), 0, 255), 26),
                                        Rgba(255, 255, Math.Clamp((int)(236 * pulse), 0, 255), 132)
                                    },
                                    Positions = new[] { 0f, 0.35f, 0.72f, 1f }
                                };
                                gg.FillPath(br, gp);
                            }
                            var clip = gg.Save(); gg.SetClip(gp, CombineMode.Intersect);
                            using (var s1 = new SolidBrush(Rgba(Math.Clamp((int)(225 * pulse), 0, 255), 255, 212, 76))) gg.FillPolygon(s1, shard1);
                            using (var s2 = new SolidBrush(Rgba(Math.Clamp((int)(175 * pulse), 0, 255), 255, 134, 18))) gg.FillPolygon(s2, shard2);
                            using (var darkVein = Round(Rgba(205, 36, 12, 4), 1.15f))
                            {
                                gg.DrawLine(darkVein, veins[0], veins[1]);
                                gg.DrawLine(darkVein, veins[2], veins[3]);
                                gg.DrawLine(darkVein, veins[6], veins[7]);
                            }
                            using (var hiVein = Round(Rgba(Math.Clamp((int)(225 * pulse), 0, 255), 255, 242, 152), 0.95f))
                                gg.DrawLine(hiVein, veins[4], veins[5]);
                            // High-contrast glowing broken ◇ emblem inside the molten crystal face
                            if (ringVis > 0.02f)
                            {
                                using (var g1 = Round(Rgba(Math.Clamp((int)(195 * pulse * ringVis), 0, 255), 255, 102, 10), 4.0f)) gg.DrawLines(g1, ringPts);
                                using (var g2 = Round(Rgba(Math.Clamp((int)(250 * pulse * ringVis), 0, 255), 255, 196, 68), 2.35f)) gg.DrawLines(g2, ringPts);
                                using (var g3 = Round(Rgba(Math.Clamp((int)(255 * ringVis), 0, 255), 255, 252, 240), 1.35f)) gg.DrawLines(g3, ringPts);
                            }
                            // Crisp upper-right translucent glass sheen accent
                            var sheen = new[] { pts[0], pts[3], P((pts[3].X + pts[2].X) * 0.44f, (pts[3].Y + pts[2].Y) * 0.44f), P((pts[0].X + pts[1].X) * 0.28f, (pts[0].Y + pts[1].Y) * 0.28f) };
                            using (var sh = new SolidBrush(Rgba(Math.Clamp((int)(54 + 42 * spec), 0, 255), 240, 248, 255))) gg.FillPolygon(sh, sheen);
                            gg.Restore(clip);
                            // Crisp solid anime black ink facet outline
                            using (var pen = Round(ink, 1.20f)) gg.DrawPath(pen, gp);
                        }
                    }
                });
                continue;
            }

            items.Add(new DrawItem {
                z = zAvg + (role == 1 ? 0.16f : 0.08f),
                haloPoly = pts,
                draw = gg => {
                    if (role == 1)
                    {
                        // Iconic PRTS gleaming pure ice-white / cool-silver upper-right triangular specular bevel!
                        int rHi = Math.Clamp((int)(242 + 13 * diff), 0, 255);
                        int gHi = Math.Clamp((int)(248 + 7 * diff), 0, 255);
                        int rLo = Math.Clamp((int)(142 + 52 * diff), 0, 255);
                        int gLo = Math.Clamp((int)(172 + 46 * diff), 0, 255);
                        int bLo = Math.Clamp((int)(200 + 38 * diff), 0, 255);
                        using (var br = new LinearGradientBrush(pts[0], pts[1], Rgba(255, rHi, gHi, 255), Rgba(255, rLo, gLo, bLo)))
                            gg.FillPolygon(br, pts);
                        using (var hi = Round(Rgba(235, 255, 255, 255), 1.15f))
                            gg.DrawLine(hi, pts[0], pts[2]);
                    }
                    else if (role == 2)
                    {
                        // Far-right cool metallic slate-blue bevel facet
                        int r0 = Math.Clamp((int)(92 + 95 * diff + 45 * spec), 0, 255);
                        int g0 = Math.Clamp((int)(116 + 92 * diff + 42 * spec), 0, 255);
                        int b0 = Math.Clamp((int)(146 + 82 * diff + 38 * spec), 0, 255);
                        using (var br = new LinearGradientBrush(pts[0], pts[2], Rgba(255, r0, g0, b0), Style.Rgb("1C2332")))
                            gg.FillPolygon(br, pts);
                    }
                    else if (role == 3)
                    {
                        // High-contrast cel-shaded dark obsidian & rich midnight-indigo left/upper crystal facets
                        Color cTop = tag == 3 ? Style.Rgb("2C3F68") : tag == 2 ? Style.Rgb("3E2A22") : tag == 1 ? Style.Rgb("323D54") : Style.Rgb("1D2436");
                        Color cBot = tag == 3 ? Style.Rgb("12192B") : tag == 2 ? Style.Rgb("1A161E") : Style.Rgb("11141E");
                        int r0 = Math.Clamp((int)(cTop.R * (0.72f + 0.55f * diff) + 42 * spec), 0, 255);
                        int g0 = Math.Clamp((int)(cTop.G * (0.72f + 0.55f * diff) + 42 * spec), 0, 255);
                        int b0 = Math.Clamp((int)(cTop.B * (0.72f + 0.55f * diff) + 48 * spec), 0, 255);
                        using (var br = new LinearGradientBrush(gA, gB, Rgba(255, r0, g0, b0), cBot))
                            gg.FillPolygon(br, pts);
                        // Subtle warm amber internal refraction streak on mid-left facet matching PRTS artwork
                        if (tag == 3)
                        {
                            using (var streak = Round(Rgba(165, 224, 134, 42), 1.0f))
                                gg.DrawLine(streak, P((pts[0].X + pts[1].X) * 0.52f, (pts[0].Y + pts[1].Y) * 0.52f), P((pts[1].X + pts[2].X) * 0.52f, (pts[1].Y + pts[2].Y) * 0.52f));
                        }
                    }
                    else if (role == 4)
                    {
                        // Warm smoky-obsidian & glowing molten-copper lower/right facets catching fiery core bounce!
                        Color cWarm = tag == 2 ? Style.Rgb("C96718") : tag == 1 ? Style.Rgb("8E4212") : Style.Rgb("5E2A0D");
                        int r0 = Math.Clamp((int)(cWarm.R * (0.74f + 0.52f * diff) + 32 * spec), 0, 255);
                        int g0 = Math.Clamp((int)(cWarm.G * (0.74f + 0.52f * diff) + 26 * spec), 0, 255);
                        int b0 = Math.Clamp((int)(cWarm.B * (0.74f + 0.52f * diff) + 18 * spec), 0, 255);
                        using (var br = new LinearGradientBrush(gA, gB, Rgba(255, r0, g0, b0), Style.Rgb("1A100C")))
                            gg.FillPolygon(br, pts);
                    }
                    else
                    {
                        // Thick 7.0-unit equatorial 3D side-wall girdle facets (creates bold chunky block depth from every angle!)
                        Color wHi = tag == 3 ? Style.Rgb("D0E4F8") : tag == 2 ? Style.Rgb("A65218") : tag == 0 ? Style.Rgb("45536E") : Style.Rgb("27314A");
                        Color wLo = tag == 3 ? Style.Rgb("485C78") : tag == 2 ? Style.Rgb("26130A") : Style.Rgb("121520");
                        int r0 = Math.Clamp((int)(wHi.R * (0.68f + 0.54f * diff) + 48 * spec), 0, 255);
                        int g0 = Math.Clamp((int)(wHi.G * (0.68f + 0.54f * diff) + 48 * spec), 0, 255);
                        int b0 = Math.Clamp((int)(wHi.B * (0.68f + 0.54f * diff) + 52 * spec), 0, 255);
                        using (var br = new LinearGradientBrush(gA, gB, Rgba(255, r0, g0, b0), wLo))
                            gg.FillPolygon(br, pts);
                    }
                    // Crisp solid anime black ink border on EVERY facet junction!
                    using (var pen = Round(ink, 1.15f)) gg.DrawPolygon(pen, pts);
                }
            });
        }

        // Three 3D-orbiting golden-amber 4-point sparkles (genuinely pass behind and in front of the chunky crystal!)
        for (int i = 0; i < 3; i++)
        {
            float a = time * 2.35f + i * 2.094395f;
            float tw = clamp01(0.45f + 0.55f * sin(time * 6.5f + i * 2.2f));
            float tiltO = 0.45f + i * 0.32f;
            V3 moteW = new V3(cos(a) * (13.6f + i * 0.55f), sin(a) * cos(tiltO) * 12.2f, sin(a + 0.55f) * 11.4f);
            PointF mp = Proj3(moteW);
            float mr = (1.15f + 0.95f * tw) * (92f / max(26f, 92f - moteW.z));
            Color mc = i == 1 ? Rgba(Math.Clamp((int)(245 * tw), 0, 255), 255, 242, 168) : Rgba(Math.Clamp((int)(235 * tw), 0, 255), 255, 198, 76);
            items.Add(new DrawItem {
                z = moteW.z,
                draw = gg => {
                    using (var sb = new SolidBrush(mc))
                        gg.FillPolygon(sb, new[] { P(mp.X, mp.Y + mr * 1.4f), P(mp.X + mr, mp.Y), P(mp.X, mp.Y - mr * 1.4f), P(mp.X - mr, mp.Y) });
                }
            });
        }

        // Bold crisp anime BLACK outer silhouette halo (#15161D, zero white sticker border!)
        RenderScene3D(g, items, ink, 3.1f);
        g.Restore(st);
    }

    /// True 3D PRTS 合成玉 (Orundum): 45° chamfered crimson-ruby square prism + recessed dark-red square pit +
    /// charcoal-gunmetal chassis & arched top bridge + 4 twin-step brushed-metal electrodes + bottom-left double-diamond emblem + 3D red-gold dust.
    public static void DrawOrundum(Graphics g, float x, float y, float scale, float angleRad, float time)
    {
        var st = g.Save();
        g.TranslateTransform(x, y); g.ScaleTransform(scale, scale);

        float pitch = 0.48f + 0.14f * sin(time * 2.1f);
        float yaw = -0.30f + 0.38f * sin(time * 1.45f) + angleRad * 0.45f;
        float roll = 0.7854f + angleRad * 0.45f + 0.08f * sin(time * 1.8f);
        Mat3 rot = Mat3.Euler(pitch, yaw, roll);
        float pulse = 0.86f + 0.14f * sin(time * 5.0f);

        var items = new List<DrawItem>(48);
        Color ink = Style.Rgb("181A1E");
        Color gunDark = Style.Rgb("22252C");
        Color gunFrame = Style.Rgb("323742");
        Color rubyDeep = Style.Rgb("5A080C");
        Color rubyMid = Style.Rgb("C4161C");
        Color rubyHot = Style.Rgb("FF4A36");

        // 1. Four twin-step brushed metallic electrode rods protruding along ±X, ±Y (true 3D occlusion & perspective)
        V3[] dirs = { new V3(1, 0, 0), new V3(-1, 0, 0), new V3(0, 1, 0), new V3(0, -1, 0) };
        foreach (var d in dirs)
        {
            V3 w0 = rot.Mul(d * 6.0f + new V3(0, 0, -0.3f));
            V3 w1 = rot.Mul(d * 8.6f + new V3(0, 0, -0.3f));
            V3 w2 = rot.Mul(d * 13.0f + new V3(0, 0, -0.3f));
            // Inner thicker gunmetal collar step
            AddMetalRod3D(items, w0, w1, 2.7f, Style.Rgb("383E48"), Style.Rgb("BAC4D0"), ink, true, 0.2f);
            // Outer sleek brushed chrome electrode shaft
            AddMetalRod3D(items, w1, w2, 1.75f, Style.Rgb("68717E"), Style.Rgb("F2F6FA"), ink, true, 0.35f);
        }

        // 2. Dark charcoal-gunmetal outer cradle chassis (back/lower casing)
        AddBox3D(items, rot, new V3(0, 0, -1.15f), 7.5f, 7.5f, 2.15f, gunDark, ink, 1.15f, true, 0.44f, 0.58f, 0.24f, -0.2f);

        // 4 corner metal bumper brackets framing the ruby block
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sy in new[] { -1f, 1f })
                AddBox3D(items, rot, new V3(sx * 6.45f, sy * 6.45f, 0.6f), 1.35f, 1.35f, 1.95f, gunFrame, ink, 0.9f, false, 0.45f, 0.60f, 0.30f, 0.1f);

        // 3. Thick chamfered crimson-ruby square prism (base half=6.15 at z=-0.3..+1.8, beveled top table half=4.55 at z=+3.35)
        float bH = 6.15f, tH = 4.55f, zBot = -0.3f, zMid = 1.85f, zTop = 3.35f;
        V3[] bot = { rot.Mul(new V3(-bH, -bH, zBot)), rot.Mul(new V3(bH, -bH, zBot)), rot.Mul(new V3(bH, bH, zBot)), rot.Mul(new V3(-bH, bH, zBot)) };
        V3[] mid = { rot.Mul(new V3(-bH, -bH, zMid)), rot.Mul(new V3(bH, -bH, zMid)), rot.Mul(new V3(bH, bH, zMid)), rot.Mul(new V3(-bH, bH, zMid)) };
        V3[] top = { rot.Mul(new V3(-tH, -tH, zTop)), rot.Mul(new V3(tH, -tH, zTop)), rot.Mul(new V3(tH, tH, zTop)), rot.Mul(new V3(-tH, tH, zTop)) };

        for (int i = 0; i < 4; i++)
        {
            int j = (i + 1) % 4;
            // Lower vertical ruby side walls
            AddPolyFace(items, new[] { bot[i], bot[j], mid[j], mid[i] }, rubyDeep, ink, 0.95f, true, true, 0.48f, 0.68f, 10f, 0.22f, 0.18f, 0.3f);
            // Upper 45° chamfered glowing ruby bevel facets
            Color bevCol = (i == 1 || i == 2) ? rubyHot : rubyMid;
            AddPolyFace(items, new[] { mid[i], mid[j], top[j], top[i] }, bevCol, Rgba(210, 255, 220, 200), 0.72f, true, true, 0.52f, 0.62f, 16f, 0.42f, 0.20f, 0.5f);
        }

        // Top glowing ruby table with sharp warm-white edge glint + recessed dark-crimson square pit!
        V3 topN = rot.Mul(new V3(0, 0, 1));
        if (topN.z > 0.10f)
        {
            var topPts = new[] { Proj3(top[0]), Proj3(top[1]), Proj3(top[2]), Proj3(top[3]) };
            float pH = 1.88f, pBot = 2.45f;
            V3[] pitRim = { rot.Mul(new V3(-pH, -pH, zTop + 0.05f)), rot.Mul(new V3(pH, -pH, zTop + 0.05f)), rot.Mul(new V3(pH, pH, zTop + 0.05f)), rot.Mul(new V3(-pH, pH, zTop + 0.05f)) };
            V3[] pitIn = { rot.Mul(new V3(-1.28f, -1.28f, pBot)), rot.Mul(new V3(1.28f, -1.28f, pBot)), rot.Mul(new V3(1.28f, 1.28f, pBot)), rot.Mul(new V3(-1.28f, 1.28f, pBot)) };
            var rimPts = new[] { Proj3(pitRim[0]), Proj3(pitRim[1]), Proj3(pitRim[2]), Proj3(pitRim[3]) };
            var inPts = new[] { Proj3(pitIn[0]), Proj3(pitIn[1]), Proj3(pitIn[2]), Proj3(pitIn[3]) };
            float zTable = (top[0].z + top[1].z + top[2].z + top[3].z) * 0.25f + 0.75f;
            Color tableLit = LitColor(rubyMid, topN.z < 0 ? topN * -1f : topN, 0.55f, 0.58f, 18f, 0.34f, 0.14f);
            items.Add(new DrawItem {
                z = zTable,
                haloPoly = topPts,
                draw = gg => {
                    using (var gp = new GraphicsPath())
                    {
                        gp.AddPolygon(topPts);
                        using (var pgb = new PathGradientBrush(gp) { CenterColor = Rgba(255, (int)(255 * pulse), 74, 54), SurroundColors = new[] { tableLit, rubyDeep, tableLit, rubyHot } })
                            gg.FillPath(pgb, gp);
                    }
                    // Diagonal internal crimson facet sheen
                    using (var sheen = new SolidBrush(Rgba((int)(115 * pulse), 255, 195, 175)))
                        gg.FillPolygon(sheen, new[] { topPts[1], topPts[2], P((topPts[2].X + topPts[3].X) * 0.5f, (topPts[2].Y + topPts[3].Y) * 0.5f), P((topPts[0].X + topPts[1].X) * 0.5f, (topPts[0].Y + topPts[1].Y) * 0.5f) });
                    // Sharp warm-white bevel specular along upper ruby edges
                    using (var spec = Round(Rgba(235, 255, 238, 228), 1.0f))
                    {
                        gg.DrawLine(spec, topPts[1], topPts[2]);
                        gg.DrawLine(spec, topPts[2], topPts[3]);
                    }
                    // Recessed dark-crimson square pit in center of top face
                    using (var wallBr = new SolidBrush(Style.Rgb("4A060A"))) gg.FillPolygon(wallBr, rimPts);
                    using (var pitBr = new SolidBrush(Style.Rgb("260205"))) gg.FillPolygon(pitBr, inPts);
                    using (var pitLip = Round(Rgba(240, 255, 118, 96), 0.95f)) gg.DrawPolygon(pitLip, rimPts);
                    using (var pitEdge = Round(Style.Rgb("180203"), 0.75f)) gg.DrawPolygon(pitEdge, inPts);
                }
            });
        }

        // 4. Arched dark charcoal-gunmetal top bridge bar spanning cleanly over the ruby crystal (step_4.png signature!)
        V3 brA = rot.Mul(new V3(-7.0f, 3.6f, 2.0f));
        V3 brB = rot.Mul(new V3(-2.6f, 3.4f, 4.55f));
        V3 brC = rot.Mul(new V3(3.4f, -2.6f, 4.55f));
        V3 brD = rot.Mul(new V3(3.6f, -7.0f, 2.0f));
        AddMetalRod3D(items, brA, brB, 1.95f, gunDark, Style.Rgb("666E7C"), ink, false, 1.2f);
        AddMetalRod3D(items, brB, brC, 2.15f, Style.Rgb("20232A"), Style.Rgb("8892A2"), ink, false, 1.4f);
        AddMetalRod3D(items, brC, brD, 1.95f, gunDark, Style.Rgb("666E7C"), ink, false, 1.2f);

        // 5. 3D orbiting crimson-gold crystal dust motes (true front/back Z sorting)
        for (int i = 0; i < 4; i++)
        {
            float a = time * 2.5f + i * (PI * 0.5f);
            float tw = clamp01(0.45f + 0.55f * sin(time * 6.8f + i * 1.9f));
            V3 moteW = new V3(cos(a) * 13.8f, sin(a) * 11.4f, sin(a + 0.9f) * 9.5f);
            PointF mp = Proj3(moteW);
            float mr = (1.15f + 0.95f * tw) * (92f / max(26f, 92f - moteW.z));
            Color mc = i % 2 == 0 ? Rgba((int)(240 * tw), 255, 86, 62) : Rgba((int)(235 * tw), 255, 214, 112);
            items.Add(new DrawItem {
                z = moteW.z,
                draw = gg => {
                    using (var sb = new SolidBrush(mc))
                        gg.FillPolygon(sb, new[] { P(mp.X, mp.Y + mr * 1.4f), P(mp.X + mr, mp.Y), P(mp.X, mp.Y - mr * 1.4f), P(mp.X - mr, mp.Y) });
                }
            });
        }

        // 6. Bottom-left tilted glowing white-and-crimson double-diamond Arknights Orundum emblem
        items.Add(new DrawItem {
            z = 16.0f,
            draw = gg => {
                var es = gg.Save();
                gg.TranslateTransform(-6.4f, -6.2f);
                gg.RotateTransform(-6f + 4f * sin(time * 2.4f));
                var outerD = new[] { P(0, 4.4f), P(4.4f, 0), P(0, -4.4f), P(-4.4f, 0) };
                var midD = new[] { P(0, 2.85f), P(2.85f, 0), P(0, -2.85f), P(-2.85f, 0) };
                var innerD = new[] { P(0, 1.35f), P(1.35f, 0), P(0, -1.35f), P(-1.35f, 0) };
                using (var glow = Round(Rgba((int)(145 * pulse), 255, 76, 48), 3.0f)) gg.DrawPolygon(glow, outerD);
                using (var wFill = new SolidBrush(Style.Rgb("FFFFFF"))) gg.FillPolygon(wFill, outerD);
                using (var rRim = Round(Style.Rgb("D63024"), 1.05f)) gg.DrawPolygon(rRim, midD);
                using (var rFill = new SolidBrush(Style.Rgb("FF5638"))) gg.FillPolygon(rFill, innerD);
                using (var wDot = new SolidBrush(Style.Rgb("FFFFFF"))) gg.FillEllipse(wDot, -0.55f, -0.55f, 1.1f, 1.1f);
                gg.Restore(es);
            }
        });

        RenderScene3D(g, items);
        g.Restore(st);
    }

    /// True 3D PRTS 应急理智浓缩液 120ml (Sanity Potion): matte charcoal tactical box with stepped upper-right tear-away opening,
    /// light-gray shockproof tray, 42°-angled 3D round-bottom glass ampoule with pulsating molten gold-amber-red liquid + glass highlight + silver nozzle,
    /// bottom-left white 6-point Rhodes medical star + bottom-right 120ml label.
    public static void DrawSanityPotion(Graphics g, float x, float y, float scale, float angleRad, float time)
    {
        var st = g.Save();
        g.TranslateTransform(x, y); g.ScaleTransform(scale, scale);

        float pitch = 0.22f + 0.11f * sin(time * 2.0f);
        float yaw = -0.34f + 0.30f * sin(time * 1.4f) + angleRad * 0.45f;
        float roll = angleRad * 0.32f + 0.05f * sin(time * 1.7f);
        Mat3 rot = Mat3.Euler(pitch, yaw, roll);
        float pulse = 0.86f + 0.14f * sin(time * 4.8f);

        var items = new List<DrawItem>(48);
        Color ink = Style.Rgb("14171C");
        Color boxDark = Style.Rgb("1B1E24");
        Color boxMid = Style.Rgb("2A2F38");
        Color boxLit = Style.Rgb("383F4B");
        Color foamLit = Style.Rgb("CFD5DC");
        Color foamMid = Style.Rgb("969EA8");

        float hx = 9.4f, hy = 9.8f, hz = 3.2f;
        V3 M(float lx, float ly, float lz) => rot.Mul(new V3(lx, ly, lz));

        // 1. 3D Tactical Protective Box side & back faces (solid 3D box thickness)
        V3 bBL = M(-hx, -hy, -hz), bBR = M(hx, -hy, -hz), bTR = M(hx, hy, -hz), bTL = M(-hx, hy, -hz);
        V3 fBL = M(-hx, -hy, hz), fBR = M(hx, -hy, hz), fTL = M(-hx, hy, hz);
        // Stepped tear-away cutout vertices on front face (exposing upper-right ampoule cradle!)
        V3 fCutTop = M(1.2f, hy, hz), fCutStepA = M(1.2f, 4.4f, hz), fCutStepB = M(4.4f, 1.4f, hz), fCutRight = M(hx, -1.6f, hz);

        // Back wall, left wall, bottom wall, top-left roof, right-lower wall
        AddPolyFace(items, new[] { bBL, bTL, bTR, bBR }, boxDark, ink, 1.0f, true, true, 0.40f, 0.55f, 10f, 0.14f, 0.10f, -0.4f);
        AddPolyFace(items, new[] { bBL, fBL, fTL, bTL }, boxMid, ink, 1.15f, true, true, 0.45f, 0.62f, 12f, 0.22f, 0.18f, -0.1f);
        AddPolyFace(items, new[] { bBL, bBR, fBR, fBL }, boxDark, ink, 1.1f, true, true, 0.36f, 0.55f, 10f, 0.14f, 0.10f, -0.1f);
        AddPolyFace(items, new[] { bTL, fTL, fCutTop, M(1.2f, hy, -hz) }, boxLit, ink, 1.1f, true, true, 0.48f, 0.64f, 14f, 0.28f, 0.18f, 0.0f);
        AddPolyFace(items, new[] { bBR, M(hx, -1.6f, -hz), fCutRight, fBR }, boxMid, ink, 1.1f, true, true, 0.42f, 0.60f, 12f, 0.20f, 0.14f, 0.0f);

        // 2. Light-gray shockproof molded foam insert tray inside the upper-right cutout (z = +0.55)
        V3 t0 = M(-3.5f, -3.5f, 0.55f), t1 = M(hx - 0.3f, -3.5f, 0.55f), t2 = M(hx - 0.3f, hy - 0.3f, 0.55f), t3 = M(-3.5f, hy - 0.3f, 0.55f);
        AddPolyFace(items, new[] { t0, t1, t2, t3 }, foamLit, foamMid, 0.85f, false, true, 0.64f, 0.46f, 8f, 0.10f, 0.08f, 0.15f);
        // Inner foam cradle side lip (gives crisp 3D recessed tray depth)
        AddPolyFace(items, new[] { M(1.2f, 4.4f, 0.55f), M(1.2f, hy - 0.3f, 0.55f), fCutTop, fCutStepA }, foamMid, ink, 0.7f, false, false, 0.55f, 0.45f, 6f, 0.08f, 0.05f, 0.25f);
        AddPolyFace(items, new[] { M(4.4f, 1.4f, 0.55f), M(hx - 0.3f, -1.6f, 0.55f), fCutRight, fCutStepB }, foamMid, ink, 0.7f, false, false, 0.52f, 0.45f, 6f, 0.08f, 0.05f, 0.25f);

        // 3. 42°-angled 3D Round-Bottom Glass Ampoule Vial + Pulsating Molten Gold-Amber Liquid + Silver Nozzle!
        V3 bulbW = M(-0.6f, -0.4f, 2.35f);
        V3 collarW = M(6.2f, 5.8f, 2.85f);
        V3 capMidW = M(9.0f, 8.4f, 2.95f);
        V3 tipW = M(11.6f, 10.8f, 3.05f);

        // Protruding silver-gray brushed metal stopper & spray nozzle extending cleanly out upper-right opening!
        AddMetalRod3D(items, collarW, capMidW, 3.65f, Style.Rgb("6C7582"), Style.Rgb("EAEFF5"), ink, true, 1.0f);
        AddMetalRod3D(items, capMidW, tipW, 2.35f, Style.Rgb("86909E"), Style.Rgb("FFFFFF"), ink, true, 1.15f);

        // Glass ampoule body & glowing molten sanity liquid (drawn cleanly at ampoule 3D depth!)
        PointF pBulb = Proj3(bulbW), pCollar = Proj3(collarW);
        float zVial = (bulbW.z + collarW.z) * 0.5f + 0.85f;
        float kVial = 92f / max(26f, 92f - zVial);
        float bulbR = 4.55f * kVial;
        items.Add(new DrawItem {
            z = zVial,
            haloSeg = (pBulb, pCollar, bulbR * 1.45f),
            draw = gg => {
                float dx = pCollar.X - pBulb.X, dy = pCollar.Y - pBulb.Y, ang = (float)Math.Atan2(dy, dx);
                float len = max(1f, hypot(dx, dy));
                var vs = gg.Save();
                gg.TranslateTransform(pBulb.X, pBulb.Y);
                gg.RotateTransform(ang * 57.29578f);

                // Warm radiant sanity-charge glow blooming out of the cutaway
                using (var glow = new SolidBrush(Rgba((int)(115 * pulse), 255, 134, 24)))
                    gg.FillEllipse(glow, -bulbR * 1.45f, -bulbR * 1.45f, bulbR * 2.9f, bulbR * 2.9f);

                // Rounded-bottom glass ampoule silhouette (local +X points along ampoule axis toward nozzle!)
                using (var vial = new GraphicsPath())
                {
                    float r = bulbR, nr = r * 0.48f;
                    vial.AddArc(-r, -r, r * 2, r * 2, 72, 216);
                    vial.AddBezier(P(r * 0.3f, r * 0.95f), P(r * 1.0f, r * 0.82f), P(len * 0.58f, nr), P(len, nr));
                    vial.AddLine(P(len, nr), P(len, -nr));
                    vial.AddBezier(P(len, -nr), P(len * 0.58f, -nr), P(r * 1.0f, -r * 0.82f), P(r * 0.3f, -r * 0.95f));
                    vial.CloseFigure();

                    // Glass chamber backing
                    using (var glassBg = new SolidBrush(Rgba(235, 70, 26, 12))) gg.FillPath(glassBg, vial);

                    // Pulsating molten gold -> amber -> deep crimson-orange sanity elixir inside the glass
                    var clip = gg.Save(); gg.SetClip(vial, CombineMode.Intersect);
                    using (var liq = new LinearGradientBrush(P(-r, r), P(len * 0.85f, -r), Style.Rgb("7A1C08"), Style.Rgb("FF6B18")))
                    {
                        var cb = new ColorBlend {
                            Colors = new[] { Style.Rgb("7A1C08"), Style.Rgb("FF6B18"), Style.Rgb("FFE07D"), Style.Rgb("FF8420") },
                            Positions = new[] { 0f, 0.38f, 0.72f, 1f }
                        };
                        liq.InterpolationColors = cb;
                        gg.FillRectangle(liq, -r * 1.2f, -r * 1.2f, len * 0.92f + r, r * 2.4f);
                    }
                    // Blazing molten gold core pulse in bulb center
                    using (var core = new SolidBrush(Rgba((int)(210 * pulse), 255, 232, 132)))
                        gg.FillEllipse(core, -r * 0.55f, -r * 0.45f, r * 1.35f, r * 0.95f);
                    // Crisp curved glass highlight crescent along upper ampoule wall
                    using (var glassHi = Round(Rgba(235, 255, 252, 245), max(0.95f, r * 0.28f)))
                        gg.DrawBezier(glassHi, P(-r * 0.55f, r * 0.52f), P(r * 0.25f, r * 0.68f), P(len * 0.55f, nr * 0.68f), P(len * 0.88f, nr * 0.56f));
                    using (var dotHi = new SolidBrush(Rgba(245, 255, 255, 255)))
                        gg.FillEllipse(dotHi, -r * 0.65f, r * 0.15f, r * 0.36f, r * 0.26f);
                    gg.Restore(clip);

                    // Crisp dark glass rim outline
                    using (var rimPen = Round(ink, 1.15f)) gg.DrawPath(rimPen, vial);
                }
                gg.Restore(vs);
            }
        });

        // 4. Matte charcoal-black tactical front cover (wrapping left & bottom with stepped tear-away cutout + worn edge highlights + Rhodes medical star + 120ml label!)
        V3 frontN = rot.Mul(new V3(0, 0, 1));
        if (frontN.z > 0.08f)
        {
            V3[] coverW = { fBL, fBR, fCutRight, fCutStepB, fCutStepA, fCutTop, fTL };
            var coverPts = coverW.Select(v => Proj3(v)).ToArray();
            Color covFill = LitColor(boxDark, frontN.z < 0 ? frontN * -1f : frontN, 0.56f, 0.52f, 12f, 0.18f, 0.16f);
            float zFront = coverW.Average(v => v.z) + 1.35f;

            // Pre-project front tactical graphics onto the front box face (z = hz + 0.15)
            PointF starC = Proj3(M(-5.4f, -1.6f, hz + 0.15f));
            var starPts = new PointF[12];
            for (int i = 0; i < 12; i++)
            {
                float a = i * PI / 6f + PI / 12f;
                float sr = i % 2 == 0 ? 3.25f : 1.18f;
                starPts[i] = Proj3(M(-5.4f + cos(a) * sr, -1.6f + sin(a) * sr, hz + 0.15f));
            }
            var barPts = new[] { Proj3(M(-8.2f, -8.4f, hz + 0.15f)), Proj3(M(-2.6f, -8.4f, hz + 0.15f)), Proj3(M(-2.6f, -6.2f, hz + 0.15f)), Proj3(M(-8.2f, -6.2f, hz + 0.15f)) };
            var tagPts = new[] { Proj3(M(1.4f, -8.9f, hz + 0.15f)), Proj3(M(8.8f, -8.9f, hz + 0.15f)), Proj3(M(8.8f, -5.6f, hz + 0.15f)), Proj3(M(1.4f, -5.6f, hz + 0.15f)) };
            PointF tagC = Proj3(M(5.1f, -7.25f, hz + 0.18f));
            PointF tagR = Proj3(M(8.6f, -7.25f, hz + 0.18f));
            float tagAng = (float)Math.Atan2(tagR.Y - tagC.Y, tagR.X - tagC.X) * 57.29578f;

            // Warm fiery splatter glow bleeding onto the torn edge of the box (matches step_12.png!)
            PointF glowAt = Proj3(M(-1.2f, -0.5f, hz + 0.12f));

            items.Add(new DrawItem {
                z = zFront,
                haloPoly = coverPts,
                draw = gg => {
                    using (var gp = new GraphicsPath())
                    {
                        gp.AddPolygon(coverPts);
                        using (var br = new SolidBrush(covFill)) gg.FillPath(br, gp);
                        var clip = gg.Save(); gg.SetClip(gp, CombineMode.Intersect);
                        // Subtle warm fiery sheen along the torn cutout edge
                        using (var warm = new SolidBrush(Rgba((int)(88 * pulse), 255, 118, 28)))
                            gg.FillEllipse(warm, glowAt.X - 6.8f, glowAt.Y - 6.2f, 13.6f, 12.4f);
                        // Distressed light-gray tactical scuff highlight along top-left & torn rim
                        using (var scuff = Round(Rgba(165, 186, 196, 208), 1.05f))
                        {
                            gg.DrawLine(scuff, coverPts[6], coverPts[5]);
                            gg.DrawLine(scuff, coverPts[5], coverPts[4]);
                            gg.DrawLine(scuff, coverPts[4], coverPts[3]);
                            gg.DrawLine(scuff, coverPts[3], coverPts[2]);
                        }
                        // Bottom-left white 6-point Rhodes Island medical star
                        using (var wBr = new SolidBrush(Style.Rgb("F5F7FA"))) gg.FillPolygon(wBr, starPts);
                        using (var dot = new SolidBrush(Style.Rgb("1B1E24"))) gg.FillEllipse(dot, starC.X - 0.65f, starC.Y - 0.65f, 1.3f, 1.3f);
                        // Bottom-left mini tactical barcode patch
                        using (var barBr = new SolidBrush(Rgba(195, 224, 230, 236))) gg.FillPolygon(barBr, barPts);
                        // Bottom-right 120ml tactical label plate
                        using (var tagBr = new SolidBrush(Style.Rgb("2E3440"))) gg.FillPolygon(tagBr, tagPts);
                        using (var tagRim = Round(Style.Rgb("FF9E32"), 0.8f)) gg.DrawLine(tagRim, tagPts[2], tagPts[3]);
                        var ts = gg.Save();
                        gg.TranslateTransform(tagC.X, tagC.Y);
                        gg.RotateTransform(tagAng);
                        gg.ScaleTransform(1f, -1f);
                        using (var fnt = new Font("Segoe UI", 2.95f, FontStyle.Bold, GraphicsUnit.World))
                        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        using (var tb = new SolidBrush(Style.Rgb("F0F4F8")))
                            gg.DrawString("120ml", fnt, tb, 0, 0, sf);
                        gg.Restore(ts);
                        gg.Restore(clip);
                        using (var rim = Round(ink, 1.25f)) gg.DrawPath(rim, gp);
                    }
                }
            });
        }

        // 5. Rising amber sanity-recharge sparks around the ampoule opening
        for (int i = 0; i < 3; i++)
        {
            float c = frac(time * 0.9f + i * 0.333f);
            float tw = sin(c * PI);
            V3 spW = M(2.0f + i * 3.2f + sin(time * 5f + i) * 1.4f, 4.5f + c * 8.5f, 4.5f + (i % 2) * 1.8f);
            PointF sp = Proj3(spW);
            float sr = 0.95f + 0.95f * tw;
            items.Add(new DrawItem {
                z = spW.z + 2.0f,
                draw = gg => {
                    using (var sb = new SolidBrush(Rgba((int)(230 * tw), 255, 198, 76)))
                        gg.FillPolygon(sb, new[] { P(sp.X, sp.Y + sr * 1.35f), P(sp.X + sr, sp.Y), P(sp.X, sp.Y - sr * 1.35f), P(sp.X - sr, sp.Y) });
                }
            });
        }

        RenderScene3D(g, items);
        g.Restore(st);
    }

    /// Unified desktop toss-toy renderer covering all 8 TossKinds (y-up canvas coordinates centered at (cx, cy)).
    public static void DrawTossItem(Graphics g, TossKind kind, float cx, float cy, float scale, float spinRad, float animTime, bool redYarn)
    {
        if (scale <= 1e-4f || !float.IsFinite(scale)) return;
        if (!float.IsFinite(spinRad)) spinRad = 0f;
        if (!float.IsFinite(animTime)) animTime = 0f;

        switch (kind)
        {
            case TossKind.carrot:
                DrawCarrot(g, cx, cy, scale * 1.02f, spinRad);
                return;
            case TossKind.originium:
                DrawOriginium(g, cx, cy, scale * 0.99f, spinRad * 0.48f, animTime);
                return;
            case TossKind.orundum:
                DrawOrundum(g, cx, cy, scale, spinRad * 0.55f, animTime);
                return;
            case TossKind.sanity:
                DrawSanityPotion(g, cx, cy, scale, spinRad * 0.42f, animTime);
                return;
            case TossKind.mouse:
            {
                var st = g.Save();
                g.TranslateTransform(cx, cy);
                g.RotateTransform((spinRad * 0.65f + 0.08f * sin(animTime * 6.0f)) * 57.29578f);
                g.ScaleTransform(scale * 0.86f, scale * 0.86f);
                g.TranslateTransform(2.2f, -1.8f);
                Plaything.mouse.Paint(g, animTime);
                g.Restore(st);
                return;
            }
            case TossKind.feather:
            {
                var st = g.Save();
                g.TranslateTransform(cx, cy);
                g.RotateTransform((spinRad * 0.55f + 0.14f * sin(animTime * 5.2f)) * 57.29578f);
                g.ScaleTransform(scale * 0.92f, scale * 0.92f);
                g.TranslateTransform(0f, 8.5f);
                Plaything.feather.Paint(g, animTime);
                g.Restore(st);
                return;
            }
            case TossKind.fish:
            {
                var st = g.Save();
                g.TranslateTransform(cx, cy);
                g.RotateTransform((spinRad * 0.72f + 0.10f * sin(animTime * 6.5f)) * 57.29578f);
                g.ScaleTransform(scale * 0.92f, scale * 0.92f);
                g.TranslateTransform(1.2f, 0f);
                Plaything.fish.Paint(g, animTime);
                g.Restore(st);
                return;
            }
            default: // TossKind.yarn
            {
                var st = g.Save();
                g.TranslateTransform(cx, cy);
                g.ScaleTransform(scale, scale);
                const float r = 11.1f;
                float wag = sin(animTime * 4.5f) * 1.4f;
                using (var gold = new SolidBrush(Style.Rgb(redYarn ? "C23A54" : "E5B437")))
                using (var white = Round(Style.Rgb("FAFAF7"), 3.4f))
                using (var thread = new Pen(gold, 1.45f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (var dark = new Pen(Style.Rgb(redYarn ? "8E2239" : "B98A1E"), 0.85f))
                using (var clip = new GraphicsPath())
                {
                    g.DrawBezier(white, 4.2f, -9.6f, 11.0f, -15.5f + wag, 13.8f, -6.8f - wag * 0.6f, 19.6f, -11.5f + wag * 0.5f);
                    using (var haloBr = new SolidBrush(Style.Rgb("FAFAF7")))
                        g.FillEllipse(haloBr, -r - 1.5f, -r - 1.5f, 2 * r + 3.0f, 2 * r + 3.0f);
                    g.DrawBezier(thread, 4.2f, -9.6f, 11.0f, -15.5f + wag, 13.8f, -6.8f - wag * 0.6f, 19.6f, -11.5f + wag * 0.5f);
                    g.FillEllipse(gold, -r, -r, 2 * r, 2 * r);
                    clip.AddEllipse(-r + 0.3f, -r + 0.3f, 2 * r - 0.6f, 2 * r - 0.6f);
                    g.SetClip(clip, CombineMode.Intersect);
                    foreach (var (turn, lines) in new[] { (0.5f, 5), (-1.0f, 4), (2.2f, 4) })
                    {
                        var ts = g.Save();
                        g.RotateTransform((turn + spinRad) * 57.29578f);
                        for (int i = 0; i < lines; i++)
                        {
                            float q = 2.0f + i * 2.25f;
                            g.DrawBezier(dark, -r, q - 3.5f, -r / 3f, q + 2.1f, r * 0.23f, q + 2.6f, r * 0.7f, q - 2.1f);
                        }
                        g.Restore(ts);
                    }
                }
                g.Restore(st);
                return;
            }
        }
    }

    /// One toy around (0, 0), about 26-28 units wide.
    public static void Paint(this Plaything toy, Graphics g, float t)
    {
        if (toy == Plaything.carrot) { DrawCarrot(g, 0, 0, 1.0f, 0.22f); return; }
        if (toy == Plaything.originium) { DrawOriginium(g, 0, 0, 1.0f, 0f, t); return; }
        if (toy == Plaything.orundum) { DrawOrundum(g, 0, 0, 0.96f, 0f, t); return; }
        if (toy == Plaything.sanity) { DrawSanityPotion(g, 0, 0, 0.96f, 0f, t); return; }
        var all = new List<GraphicsPath>(); GraphicsPath Keep(GraphicsPath p) { all.Add(p); return p; }
        void Edge(params GraphicsPath[] l) { using (var n = Round(Style.Rgb("FAFAF7"), 3.6f)) foreach (var p in l) g.DrawPath(n, p); }
        void Fill(GraphicsPath p, string k) { using (var b = new SolidBrush(Style.Rgb(k))) g.FillPath(b, p); using (var n = Round(Color.FromArgb(56, 0, 0, 0), 0.7f)) g.DrawPath(n, p); }
        void Line(GraphicsPath p, string k, float w, float al = 1) { using (var n = Round(Color.FromArgb(Math.Clamp((int)(al * 255), 0, 255), Style.Rgb(k)), w)) g.DrawPath(n, p); }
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
    /// For the tiles in the settings & tray menus.
    public static Bitmap Picture(Plaything toy, int px)
    {
        var b = new Bitmap(px, px, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(b))
        {
            Effects.Setup(g, px, px / 38f);
            if (toy == Plaything.any)
            {
                var sample = new[] { Plaything.carrot, Plaything.originium, Plaything.orundum, Plaything.sanity };
                for (int i = 0; i < 4; i++) { var st = g.Save(); g.TranslateTransform(i % 2 == 0 ? 10.3f : 27.7f, i < 2 ? 27.7f : 10.3f); g.ScaleTransform(0.49f, 0.49f); sample[i].Paint(g, 0.35f); g.Restore(st); }
            }
            else if (toy == Plaything.none) using (var n = Round(Color.FromArgb(90, 0, 0, 0), 1.7f)) { g.DrawEllipse(n, 9.9f, 9.9f, 18.2f, 18.2f); g.DrawLine(n, 12.6f, 12.6f, 25.4f, 25.4f); }
            else
            {
                float sc = toy == Plaything.originium || toy == Plaything.carrot || toy == Plaything.orundum || toy == Plaything.sanity ? 0.94f : 1.05f;
                g.TranslateTransform(19 + (toy == Plaything.mouse ? 3 : 0), 19 + (toy == Plaything.feather ? 9 : toy == Plaything.mouse ? -3 : 0));
                g.ScaleTransform(sc, sc); toy.Paint(g, 0.30f);
            }
        }
        return b;
    }
    /// Test sheet: all 8 real toys, played with the real springs, a picture every 0.35 s.
    public static void Sheet(string path)
    {
        const int cw = 200, chh = 184, cols = 18;
        int[] cast = { 1, 2, 9, 5, 0, 0, 0, 0 };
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
