using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;

/// Hand-drawn extras around the character: speech bubble, Zzz, hearts, stars, tap marks, multi-drop eggs, and cursor semantic badges. Canvas units, y up.
static class Effects
{
    static readonly Color White = Style.Rgb("FAFAF7");
    static readonly FontFamily Bubble = new[] { "Comic Sans MS", "Segoe Print", "Segoe UI Black", "Segoe UI" }.Select(n => { try { return new FontFamily(n); } catch (ArgumentException) { return null; } }).FirstOrDefault(f => f != null) ?? FontFamily.GenericSansSerif;

    /// The hand-written font only knows European letters, and GDI+ doesn't look for others by itself.
    static FontFamily BubbleFor(string s)
    {
        foreach (char c in s ?? "")
        {
            string n = c >= 0x3040 && c < 0x3100 ? "Yu Gothic UI" : c >= 0x2E80 && c < 0xA000 || c >= 0xFF00 && c < 0xFFEF ? (Lang.Now.code.StartsWith("ja") ? "Yu Gothic UI" : "Microsoft YaHei") : c >= 0xAC00 && c < 0xD7B0 ? "Malgun Gothic" : c >= 0x0900 && c < 0x0E00 ? "Nirmala UI" : c >= 0x0E00 && c < 0x0F00 ? "Leelawadee UI" : null;
            if (n == null) continue;
            lock (fonts) { if (!fonts.TryGetValue(n, out var f)) { try { f = new FontFamily(n); } catch (ArgumentException) { f = FontFamily.GenericSansSerif; } fonts[n] = f; } return f; }
        }
        return Bubble;
    }
    static readonly System.Collections.Generic.Dictionary<string, FontFamily> fonts = new System.Collections.Generic.Dictionary<string, FontFamily>();

    public static bool Active(Animator a) =>
        a.toyShow > 0.02f || a.sprinting || !string.IsNullOrEmpty(a.sayText)
        || a.act == Act.leftPaw || a.act == Act.rightPaw || a.act == Act.bothPaws
        || a.act == Act.sleep || a.act == Act.meow || a.act == Act.purr || a.act == Act.fall
        || a.act == Act.loading || a.act == Act.sing
        || a.cursorKind == CursorKind.no || a.cursorKind == CursorKind.help
        || (a.minimalCursorBadge && a.cursorKind != CursorKind.normal);

    /// Sets up `g` so that canvas units, y up, land on the picture.
    public static void Setup(Graphics g, int h, float scale, float ox = 0, float oy = 0)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.Half; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.ResetTransform(); g.TranslateTransform(-ox * scale, h + oy * scale); g.ScaleTransform(scale, -scale);
    }
    static float Sin(double x) => (float)Math.Sin(x);
    static float Cos(double x) => (float)Math.Cos(x);
    static Color Fade(Color c, double k) => Color.FromArgb(Math.Clamp((int)(c.A * Math.Max(0, Math.Min(1, k))), 0, 255), c);
    static Color Grey(double w, double k) => Fade(Color.FromArgb(Math.Clamp((int)(w * 255), 0, 255), Math.Clamp((int)(w * 255), 0, 255), Math.Clamp((int)(w * 255), 0, 255)), k);

    public static void Draw(Graphics g, Animator a, RigFrame f, Style s, bool bones = false)
    {
        float t = a.t, hx = f.head.x, hy = f.head.y, top = f.earTop.y; var accent = Style.Rgb(s.accent);
        if (a.toyShow > 0.02f) Toys.Draw(g, a);
        if (a.sprinting) DrawSprint(g, a, hx, top);
        switch (a.act)
        {
            case Act.bothPaws when s.animal == Animal.fatBunny:
                DrawGiantEgg(g, a, hx, top);
                break;
            case Act.leftPaw: case Act.rightPaw: case Act.bothPaws:
            {
                float k = (t - 0.09f) / 0.3f; if (k <= 0 || k >= 1) break;
                double way = Math.Atan2(Math.Sin(a.heading) * 0.42, Math.Cos(a.heading));
                for (int i = -2; i <= 2; i++)
                {
                    double q = way + i * 0.5; float r0 = 9 + 7 * k, r1 = r0 + 7 * (1 - k * 0.6f), ux = Cos(q), uy = Sin(q) * 0.75f;
                    Line(g, new[] { new PointF(f.paw.x + ux * r0, f.paw.y + uy * r0), new PointF(f.paw.x + ux * r1, f.paw.y + uy * r1) }, Grey(0.1, 1 - k), 1.7f, Fade(White, 0.8 * (1 - k)));
                }
                break;
            }
            case Act.loading:
                DrawLoadingHalo(g, a, hx, top);
                break;
            case Act.sing:
                DrawSingNotes(g, a, hx, top);
                break;
            case Act.sleep when t > 1.2f:
                for (int i = 0; i < 3; i++)
                {
                    float k = ((t - 1.2f) / 2.7f + i / 3f) % 1;
                    Text(g, "Z", hx + 12 + 17 * k + Sin(k * 7) * 2, top + 2 + 36 * k, 9 + 9 * k, Grey(0.15, Math.Min(1, k * 6) * (1 - k)), White, 0.15f);
                }
                break;
            case Act.meow:
            {
                float pop = Math.Min(1, t / 0.13f), fade = Math.Max(0, (t - 0.88f) / 0.22f), size = (0.62f + 0.5f * a.loudness) * (pop < 1 ? pop * 1.12f : 1) * (1 - fade * 0.35f), al = 1 - fade;
                string word = !string.IsNullOrEmpty(a.sayText) ? a.sayText : s.Says;
                DrawBubble(g, word, hx, top, Math.Cos(a.heading) > 0.2 ? 1 : -1, size, al, t);
                break;
            }
            case Act.purr:
            {
                for (int i = 0; i < 4; i++)
                {
                    float k = t / 1.5f - i * 0.16f; if (k <= 0 || k >= 1) continue;
                    Heart(g, hx + (i % 2 == 0 ? 1 : -1) * (17 + i * 4) + Sin(k * 8) * 2, top - 8 + 34 * k, 5.5f + i % 3 * 1.6f, Fade(accent, 1 - k * k), Fade(White, 1 - k * k));
                }
                float v = Sin(t * 45);
                foreach (int side in new[] { -1, 1 }) for (int i = 0; i < 2; i++)
                    {
                        float x = 120 + side * ((i == 0 ? 46 : 51) + v), c = x + side * 10 / 3f;
                        using (var p = Round(Grey(0.45, i == 0 ? 0.75 : 0.35), 1.6f)) g.DrawBezier(p, x, 82, c, 89.3f, c, 96.7f, x, 104);
                    }
                break;
            }
            case Act.fall when t > 0.8f:
            {
                double fade = Math.Min(1, (t - 0.8) * 5) * Math.Min(1, Math.Max(0, (2.6 - t) * 4));
                for (int i = 0; i < 5; i++) { double q = i / 5.0 * 2 * Math.PI + t * 4; Star(g, hx + Cos(q) * 23, hy + 27 + Sin(q) * 7, 4.2f - Sin(q), Fade(accent, fade), Fade(White, fade)); }
                break;
            }
        }
        DrawCursorBadge(g, a, hx, top);
        if (a.act != Act.meow && !string.IsNullOrEmpty(a.sayText) && a.sayT > 0f && a.sayT < 1.55f)
        {
            float bt = a.sayT;
            float pop = Math.Min(1f, (bt + 0.02f) / 0.14f);
            float fade = Math.Max(0f, Math.Min(1f, (bt - 1.22f) / 0.33f));
            float size = 0.84f * (pop < 1f ? 0.35f + 0.74f * pop : 1f) * (1f - fade * 0.28f);
            float al = (1f - fade) * Math.Min(1f, pop * 1.35f);
            DrawBubble(g, a.sayText, hx, top, Math.Cos(a.heading) > 0.2 ? 1 : -1, size, al, bt);
        }
        if (!bones) return;
        var cols = new[] { "E8536B", "4FB3E0", "E8536B", "4FB3E0", "9A6BE8", "E5B437", "62D08C", "62D08C" };
        for (int i = 0; i < f.bones.Count; i++)
        {
            var col = Style.Rgb(cols[i % 8]); var pts = f.bones[i].Select(p => new PointF(p.x, p.y)).ToArray();
            Line(g, pts, col, 1.3f, null);
            using (var p = new Pen(col, 0.7f)) foreach (var q in pts) { g.FillEllipse(Brushes.White, q.X - 1.5f, q.Y - 1.5f, 3, 3); g.DrawEllipse(p, q.X - 1.5f, q.Y - 1.5f, 3, 3); }
        }
    }

    /// Colorful rising musical notes (♪ ♫ ♬) floating around the head during silent Act.sing.
    static void DrawSingNotes(Graphics g, Animator a, float hx, float top)
    {
        string[] glyphs = { "\u266A", "\u266B", "\u266C", "\u266A" };
        Color[] palette = { Style.Rgb("4FC4EE"), Style.Rgb("FFAD38"), Style.Rgb("F06E88"), Style.Rgb("5CC89B") };
        float t = a.t;
        for (int i = 0; i < 4; i++)
        {
            float k = (t / 2.2f + i * 0.25f) % 1f;
            float alpha = Math.Min(1f, k * 5.0f) * (1f - Math.Max(0f, (k - 0.65f) / 0.35f));
            if (alpha <= 0.02f) continue;
            float side = (i % 2 == 0) ? 1f : -1f;
            float nx = Math.Min(Math.Max(hx + side * (16f + 16f * k) + Sin(k * 9.0f + i * 1.4f) * 3.5f, 16f), Rig.CanvasW - 16f);
            float ny = Math.Min(Math.Max(top + 2f + 36f * k, 20f), Rig.CanvasH - 16f);
            float sz = 11.5f + 5.0f * (float)Math.Sin(k * Math.PI);
            Text(g, glyphs[i], nx, ny, sz, Fade(palette[i], alpha), Fade(White, alpha), 0.19f);
        }
    }

    /// Soft rotating Rhodes cyan + amber Originium loading halo floating above head during Act.loading.
    static void DrawLoadingHalo(Graphics g, Animator a, float hx, float top)
    {
        float cx = Math.Min(Math.Max(hx, 26f), Rig.CanvasW - 26f);
        float cy = Math.Min(top + 18f, Rig.CanvasH - 18f);
        float rx = 16.5f, ry = 7.2f;
        float spin = a.time * 3.4f;
        using (var track = Round(Fade(White, 0.55), 3.6f))
            g.DrawEllipse(track, cx - rx, cy - ry, rx * 2, ry * 2);
        using (var baseRing = Round(Fade(Style.Rgb("2A3340"), 0.55), 1.6f))
            g.DrawEllipse(baseRing, cx - rx, cy - ry, rx * 2, ry * 2);

        const int segs = 12;
        for (int i = 0; i < segs; i++)
        {
            float q0 = spin + i * (float)(2 * Math.PI / segs);
            float q1 = q0 + 0.34f;
            float fade = (i + 1f) / segs;
            Color col = i >= segs - 4 ? Style.Rgb("FFAD38") : Style.Rgb("4FC4EE");
            var p0 = new PointF(cx + Cos(q0) * rx, cy + Sin(q0) * ry);
            var p1 = new PointF(cx + Cos(q1) * rx, cy + Sin(q1) * ry);
            using (var pen = Round(Fade(col, 0.25 + 0.72 * fade), 2.3f))
                g.DrawLine(pen, p0, p1);
        }
        // Bright orbiting Originium diamond lead pip
        float lx = cx + Cos(spin) * rx, ly = cy + Sin(spin) * ry;
        DiamondSpark(g, lx, ly, 3.8f, 1.4f, Style.Rgb("FFF4CE"), Style.Rgb("FF9422"), Fade(White, 0.9), 1.6f);
    }

    /// Cursor semantic side badges: red-white × for no, cyan-white ? for help, and mini I / ↔ / + badges in minimal cursor mode.
    static void DrawCursorBadge(Graphics g, Animator a, float hx, float top)
    {
        if (a.act == Act.fall || a.act == Act.sleep || a.act == Act.roll) return;
        var k = a.cursorKind;
        bool showNo = k == CursorKind.no;
        bool showHelp = k == CursorKind.help;
        bool showMin = a.minimalCursorBadge && (k == CursorKind.text || k == CursorKind.resize || k == CursorKind.cross);
        if (!showNo && !showHelp && !showMin) return;

        float side = Math.Cos(a.heading) > 0.1f ? -1f : 1f;
        float bob = Sin(a.time * 6.0f) * 1.4f;
        float bx = Math.Min(Math.Max(hx + side * 32f, 16f), Rig.CanvasW - 16f);
        float by = Math.Min(Math.Max(top + 4f + bob, 22f), Rig.CanvasH - 16f);

        if (showNo)
        {
            float r = 9.2f;
            using (var halo = new SolidBrush(Fade(White, 0.96))) g.FillEllipse(halo, bx - r - 2.0f, by - r - 2.0f, (r + 2.0f) * 2, (r + 2.0f) * 2);
            using (var fill = new SolidBrush(Style.Rgb("E84A5F"))) g.FillEllipse(fill, bx - r, by - r, r * 2, r * 2);
            using (var rim = Round(Style.Rgb("1A1B20"), 1.35f)) g.DrawEllipse(rim, bx - r, by - r, r * 2, r * 2);
            using (var xPen = Round(Style.Rgb("FFFFFF"), 2.4f))
            {
                g.DrawLine(xPen, bx - 4.0f, by - 4.0f, bx + 4.0f, by + 4.0f);
                g.DrawLine(xPen, bx - 4.0f, by + 4.0f, bx + 4.0f, by - 4.0f);
            }
        }
        else if (showHelp)
        {
            float r = 9.4f;
            using (var halo = new SolidBrush(Fade(White, 0.96))) g.FillEllipse(halo, bx - r - 2.0f, by - r - 2.0f, (r + 2.0f) * 2, (r + 2.0f) * 2);
            using (var fill = new SolidBrush(Style.Rgb("4FC4EE"))) g.FillEllipse(fill, bx - r, by - r, r * 2, r * 2);
            using (var rim = Round(Style.Rgb("1A1B20"), 1.35f)) g.DrawEllipse(rim, bx - r, by - r, r * 2, r * 2);
            Text(g, "?", bx, by - 0.3f, 12.5f, Style.Rgb("FFFFFF"), null, 0f);
        }
        else
        {
            // Minimal cursor mode lightweight side badge: I (text) / ↔ (resize) / + (cross)
            float r = 8.0f;
            using (var halo = new SolidBrush(Fade(White, 0.94))) g.FillEllipse(halo, bx - r - 1.8f, by - r - 1.8f, (r + 1.8f) * 2, (r + 1.8f) * 2);
            using (var fill = new SolidBrush(Style.Rgb("1E242E"))) g.FillEllipse(fill, bx - r, by - r, r * 2, r * 2);
            using (var rim = Round(Style.Rgb("4FC4EE"), 1.35f)) g.DrawEllipse(rim, bx - r, by - r, r * 2, r * 2);
            using (var pen = Round(Style.Rgb("7BE0FF"), 1.8f))
            {
                if (k == CursorKind.text)
                {
                    g.DrawLine(pen, bx, by - 4.2f, bx, by + 4.2f);
                    g.DrawLine(pen, bx - 2.6f, by + 4.2f, bx + 2.6f, by + 4.2f);
                    g.DrawLine(pen, bx - 2.6f, by - 4.2f, bx + 2.6f, by - 4.2f);
                }
                else if (k == CursorKind.resize)
                {
                    g.DrawLine(pen, bx - 4.4f, by, bx + 4.4f, by);
                    g.DrawLine(pen, bx - 4.4f, by, bx - 2.1f, by + 2.2f);
                    g.DrawLine(pen, bx - 4.4f, by, bx - 2.1f, by - 2.2f);
                    g.DrawLine(pen, bx + 4.4f, by, bx + 2.1f, by + 2.2f);
                    g.DrawLine(pen, bx + 4.4f, by, bx + 2.1f, by - 2.2f);
                }
                else // cross
                {
                    g.DrawLine(pen, bx - 4.2f, by, bx + 4.2f, by);
                    g.DrawLine(pen, bx, by - 4.2f, bx, by + 4.2f);
                }
            }
        }
    }

    static void DrawBubble(Graphics g, string word, float hx, float top, float left, float size, float al, float t)
    {
        if (string.IsNullOrEmpty(word) || size <= 0.05f || al <= 0.02f) return;
        float fontSize = word.Length <= 6 ? 23f : word.Length <= 10 ? 17.5f : 14.5f;
        float pad = word.Length > 8 ? 38f : 28f;
        float rawW = Math.Max(60f, Width(word, fontSize) + pad);
        float maxW = (Rig.CanvasW - 14f) / Math.Max(0.4f, size);
        if (rawW > maxW)
        {
            float shrink = Math.Max(0.52f, (maxW - pad) / Math.Max(20f, rawW - pad));
            fontSize *= shrink;
            rawW = Math.Max(60f, Math.Min(maxW, Width(word, fontSize) + pad));
        }
        float half = rawW / 2f * size;
        float x = Math.Min(Math.Max(hx + left * 26f, half + 5f), Rig.CanvasW - half - 5f);
        float y = Math.Min(top + 25f, Rig.CanvasH - 22f);
        var st = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(size, size);
        foreach (var (dx, dy, r) in new[] { (-left * 14f, -24f, 4.2f), (-left * 18f, -32f, 2.6f) })
            Oval(g, new RectangleF(dx - r, dy - r * 0.85f, 2 * r, 1.7f * r), 2, al);
        g.RotateTransform((Sin(t * 18) * 0.02f + 0.02f) * 57.3f);
        Oval(g, new RectangleF(-rawW / 2f, -18f, rawW, 36f), 3, al);
        Text(g, word, 0, 0, fontSize, Grey(0.04, al), null, 0.03f);
        g.Restore(st);
    }

    /// Trailing cartoon dust puffs + panicky anime sweat drop during dizzy-recovery sprint.
    static void DrawSprint(Graphics g, Animator a, float hx, float top)
    {
        float ch = Cos(a.heading), sh = Sin(a.heading), T = a.time;
        float downward = Math.Max(0f, -sh - 0.55f) / 0.45f; // spread sideways if sprinting straight down toward viewer
        for (int i = 0; i < 4; i++)
        {
            float k = (T * 2.7f + i * 0.25f) % 1f;
            float back = 28f + k * 44f;
            float sideSign = i % 2 == 0 ? 1f : -1f;
            float lat = sideSign * (6f + 28f * downward + 7f * k) + Sin(T * 7f + i * 2.3f) * 3f;
            float wx = -back * ch - lat * sh;
            float wy = -back * sh + lat * ch;
            float wz = 5f + 14f * k;
            float px = Math.Min(Math.Max(Rig.OriginX + wx, 15f), Rig.CanvasW - 15f);
            float py = Math.Min(Math.Max(Rig.OriginY + wy * 0.42f + wz * 0.9075f, 14f), Rig.CanvasH - 16f);
            float r = (4.6f + 5.8f * Sin(k * Math.PI)) * (i % 2 == 0 ? 1.05f : 0.88f);
            float al = Math.Min(1f, k * 5.5f) * (1f - k) * 0.94f;
            if (r <= 0.6f || al <= 0.03f) continue;
            DustPuff(g, px, py, r, al);
        }

        // Cute bobbing pale-blue anime sweat drop floating cleanly beside ear/temple
        float sSide = ch > 0.1f ? -1f : 1f;
        float dropCycle = (T * 2.1f) % 1f;
        float dropFade = Math.Min(1f, dropCycle * 6f) * (1f - Math.Max(0f, (dropCycle - 0.72f) / 0.28f));
        float sx = Math.Min(Math.Max(hx + sSide * 30f, 15f), Rig.CanvasW - 15f);
        float sy = Math.Min(Math.Max(top + 7f - dropCycle * 7.5f + Sin(T * 17f) * 1.8f, 24f), Rig.CanvasH - 16f);
        SweatDrop(g, sx, sy, 1.12f, sSide * -16f, 0.96f * Math.Max(0.4f, dropFade));
    }

    static void DustPuff(Graphics g, float x, float y, float r, float al)
    {
        var fill = Fade(Style.Rgb("FFFDF8"), al);
        var edge = Fade(Style.Rgb("756E64"), al * 0.78f);
        var lobes = new[] { (0f, 0f, r), (-r * 0.72f, -r * 0.18f, r * 0.72f), (r * 0.72f, -r * 0.12f, r * 0.68f), (r * 0.12f, r * 0.52f, r * 0.62f) };
        using (var pen = new Pen(edge, 2.2f))
            foreach (var (dx, dy, rr) in lobes) g.DrawEllipse(pen, x + dx - rr, y + dy - rr, rr * 2, rr * 2);
        using (var br = new SolidBrush(fill))
            foreach (var (dx, dy, rr) in lobes) g.FillEllipse(br, x + dx - rr, y + dy - rr, rr * 2, rr * 2);
    }

    static void SweatDrop(Graphics g, float x, float y, float scale, float deg, float al)
    {
        if (al <= 0.03f) return;
        var st = g.Save();
        g.TranslateTransform(x, y); g.RotateTransform(deg); g.ScaleTransform(scale, scale);
        using (var p = new GraphicsPath())
        {
            p.AddBezier(new PointF(0, 7.6f), new PointF(1.9f, 3.2f), new PointF(5.2f, -0.5f), new PointF(4.4f, -4.0f));
            p.AddBezier(new PointF(4.4f, -4.0f), new PointF(3.6f, -7.2f), new PointF(-3.6f, -7.2f), new PointF(-4.4f, -4.0f));
            p.AddBezier(new PointF(-4.4f, -4.0f), new PointF(-5.2f, -0.5f), new PointF(-1.9f, 3.2f), new PointF(0, 7.6f));
            p.CloseFigure();
            using (var halo = Round(Fade(White, al * 0.92f), 2.8f)) g.DrawPath(halo, p);
            using (var fill = new SolidBrush(Fade(Style.Rgb("7CD6FF"), al))) g.FillPath(fill, p);
            using (var rim = Round(Fade(Style.Rgb("275C80"), al * 0.9f), 1.25f)) g.DrawPath(rim, p);
        }
        using (var glint = new SolidBrush(Fade(Color.White, al * 0.92f)))
            g.FillEllipse(glint, -2.5f, -3.0f, 2.2f, 3.8f);
        g.Restore(st);
    }

    /// Fat Bunny V6 middle-click multi-drop egg: comic golden bonk spark (0.03..0.16s) followed by a GIANT glowing 3D Originite Prime, Orundum, or 120ml Sanity Potion overhead (0.14..0.90s).
    static void DrawGiantEgg(Graphics g, Animator a, float hx, float top)
    {
        float t = a.t;

        // 1. Comic golden 4-point bonk impact spark right atop her head (t = 0.03..0.16s)
        if (t >= 0.03f && t <= 0.16f)
        {
            float k = (t - 0.03f) / 0.13f;
            float al = Math.Min(1f, k * 5.0f) * (1f - k * k * 0.72f);
            float bx = Math.Min(Math.Max(hx, 24f), Rig.CanvasW - 24f);
            float by = Math.Min(top + 5f, Rig.CanvasH - 26f);
            float r = 7.5f + 14.5f * (1f - (1f - k) * (1f - k));
            DiamondSpark(g, bx, by, r, r * 0.34f, Fade(Style.Rgb("FFE36E"), al), Fade(Style.Rgb("FF7A14"), al * 0.96f), Fade(White, al * 0.96f), 2.8f);
            for (int i = 0; i < 4; i++)
            {
                double q = (i * 0.5 + 0.25) * Math.PI;
                float r0 = 8.5f + 9.5f * k, r1 = r0 + 10f * (1f - 0.40f * k), ux = Cos(q), uy = Sin(q);
                Line(g, new[] { new PointF(bx + ux * r0, by + uy * r0), new PointF(bx + ux * r1, by + uy * r1) }, Fade(Style.Rgb("FF8418"), al), 2.4f, Fade(White, al * 0.94f));
            }
        }

        // 2. Giant glowing 3D PRTS drop popping up proudly above her head (t = 0.14..0.90s)
        if (t < 0.14f || t > 0.90f) return;

        float popScale = 1f, rise = 0f, bob = 0f, tilt = 0f, exitScale = 1f, alpha = 1f;
        if (t < 0.28f)
        {
            float p = (t - 0.14f) / 0.14f;
            float ease = 1f - (1f - p) * (1f - p);
            popScale = Math.Max(0.08f, ease + Sin(p * Math.PI) * 0.24f);
            rise = -14f * (1f - ease);
            alpha = Math.Min(1f, p * 3.5f);
        }
        else if (t <= 0.76f)
        {
            float u = t - 0.28f;
            popScale = 1f + 0.032f * Sin(u * 15f);
            bob = Sin(u * 11f) * 2.5f;
            tilt = Sin(u * 7.5f) * 0.075f;
        }
        else
        {
            float q = (t - 0.76f) / 0.14f;
            exitScale = Math.Max(0.05f, 1f - 0.42f * q * q);
            alpha = Math.Max(0f, 1f - q);
            rise = 6f * q;
        }
        if (alpha <= 0.02f) return;

        EggDrop drop = a.eggDrop == EggDrop.random ? EggDrop.originium : a.eggDrop;
        float baseScale = drop == EggDrop.originium ? 2.22f : 2.15f;
        float scale = baseScale * popScale * exitScale;
        float cx = Math.Min(Math.Max(hx, 46f), Rig.CanvasW - 46f);
        float maxCy = Rig.CanvasH - Math.Max(40f, 17.5f * scale);
        float cy = Math.Min(top + 34f + rise + bob, maxCy);

        // Theme aura palette per drop: golden-amber (Originite Prime), crimson-gold gacha (Orundum), fiery-orange charge (Sanity Potion)
        Color cOuter, cInner, cRingOut, cRingIn, cRay, cSparkFill, cSparkRim;
        if (drop == EggDrop.orundum)
        {
            cOuter = Style.Rgb("D81E28"); cInner = Style.Rgb("FF6E54"); cRingOut = Style.Rgb("E83430");
            cRingIn = Style.Rgb("FFE8B6"); cRay = Style.Rgb("FFD175"); cSparkFill = Style.Rgb("FFF0CC"); cSparkRim = Style.Rgb("E83428");
        }
        else if (drop == EggDrop.sanity)
        {
            cOuter = Style.Rgb("FF6414"); cInner = Style.Rgb("FFD05E"); cRingOut = Style.Rgb("FF8A1E");
            cRingIn = Style.Rgb("FFF6D4"); cRay = Style.Rgb("FFE48C"); cSparkFill = Style.Rgb("FFF6D0"); cSparkRim = Style.Rgb("FF7614");
        }
        else
        {
            cOuter = Style.Rgb("FF9E22"); cInner = Style.Rgb("FFD966"); cRingOut = Style.Rgb("FFAC2E");
            cRingIn = Style.Rgb("FFF5CC"); cRay = Style.Rgb("FFE285"); cSparkFill = Style.Rgb("FFF5C4"); cSparkRim = Style.Rgb("FFA428");
        }

        float pulse = 0.90f + 0.10f * Sin(a.time * 12f);
        float haloR = 14.0f * scale * pulse;
        using (var outerGlow = new SolidBrush(Fade(cOuter, alpha * 0.20f)))
            g.FillEllipse(outerGlow, cx - haloR * 1.18f, cy - haloR * 1.18f, haloR * 2.36f, haloR * 2.36f);
        using (var innerGlow = new SolidBrush(Fade(cInner, alpha * 0.24f)))
            g.FillEllipse(innerGlow, cx - haloR * 0.94f, cy - haloR * 0.94f, haloR * 1.88f, haloR * 1.88f);
        using (var ringOut = Round(Fade(cRingOut, alpha * 0.62f), 2.8f))
            g.DrawEllipse(ringOut, cx - haloR, cy - haloR, haloR * 2f, haloR * 2f);
        using (var ringIn = Round(Fade(cRingIn, alpha * 0.82f), 1.2f))
            g.DrawEllipse(ringIn, cx - haloR, cy - haloR, haloR * 2f, haloR * 2f);

        for (int i = 0; i < 8; i++)
        {
            double q = i * Math.PI / 4.0 + a.time * 0.9;
            float r0 = haloR * 0.96f, r1 = haloR * (i % 2 == 0 ? 1.20f : 1.11f);
            float ux = Cos(q), uy = Sin(q);
            float x1 = Math.Min(Math.Max(cx + ux * r1, 5f), Rig.CanvasW - 5f);
            float y1 = Math.Min(Math.Max(cy + uy * r1, 5f), Rig.CanvasH - 5f);
            using (var ray = Round(Fade(cRay, alpha * (i % 2 == 0 ? 0.78f : 0.50f)), i % 2 == 0 ? 1.6f : 1.1f))
                g.DrawLine(ray, cx + ux * r0, cy + uy * r0, x1, y1);
        }

        void PaintDrop(Graphics tg, float px, float py, float sc)
        {
            if (drop == EggDrop.orundum) Toys.DrawOrundum(tg, px, py, sc, tilt, a.time);
            else if (drop == EggDrop.sanity) Toys.DrawSanityPotion(tg, px, py, sc, tilt, a.time);
            else Toys.DrawOriginium(tg, px, py, sc, tilt, a.time);
        }

        if (alpha >= 0.98f)
        {
            PaintDrop(g, cx, cy, scale);
        }
        else
        {
            const int px = 160;
            float half = 18.5f * scale;
            using (var tmp = new Bitmap(px, px, PixelFormat.Format32bppPArgb))
            {
                using (var tg = Graphics.FromImage(tmp))
                {
                    Setup(tg, px, px / 37f);
                    PaintDrop(tg, 18.5f, 18.5f, 1f);
                }
                using (var ia = new ImageAttributes())
                {
                    ia.SetColorMatrix(new ColorMatrix { Matrix33 = alpha });
                    g.DrawImage(tmp, new[] { new PointF(cx - half, cy + half), new PointF(cx + half, cy + half), new PointF(cx - half, cy - half) }, new RectangleF(0, 0, px, px), GraphicsUnit.Pixel, ia);
                }
            }
        }

        // 4 twinkling themed diamond sparkles orbiting the giant drop
        for (int i = 0; i < 4; i++)
        {
            double ang = i * (Math.PI / 2.0) + 0.55 + a.time * 1.6;
            float tw = 0.52f + 0.48f * Sin(a.time * 10.5f + i * 1.7f);
            float dist = (14.4f + (i % 2) * 2.0f) * scale;
            float sx = Math.Min(Math.Max(cx + Cos(ang) * dist, 7f), Rig.CanvasW - 7f);
            float sy = Math.Min(Math.Max(cy + Sin(ang) * dist * 0.92f, 7f), Rig.CanvasH - 7f);
            float sr = (3.4f + 2.4f * tw) * Math.Min(1.15f, popScale * exitScale);
            DiamondSpark(g, sx, sy, sr, sr * 0.36f, Fade(cSparkFill, alpha * tw), Fade(cSparkRim, alpha * tw * 0.9f), Fade(White, alpha * tw * 0.85f), 1.6f);
        }
    }

    static void DiamondSpark(Graphics g, float x, float y, float outerR, float innerR, Color fill, Color rim, Color halo, float haloW)
    {
        if (outerR <= 0.4f || fill.A == 0) return;
        var pts = new PointF[8];
        for (int i = 0; i < 8; i++)
        {
            double q = i * Math.PI / 4.0;
            float r = i % 2 == 0 ? outerR : innerR;
            pts[i] = new PointF(x + Cos(q) * r, y + Sin(q) * r);
        }
        using (var p = new GraphicsPath())
        {
            p.AddPolygon(pts);
            using (var h = Round(halo, haloW)) g.DrawPath(h, p);
            using (var b = new SolidBrush(fill)) g.FillPath(b, p);
            using (var e = Round(rim, 1.0f)) g.DrawPath(e, p);
        }
    }

    static Pen Round(Color c, float w) => new Pen(c, w) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    static void Line(Graphics g, PointF[] p, Color c, float w, Color? halo)
    {
        if (halo is Color h) using (var q = Round(h, w + 2.4f)) g.DrawLines(q, p);
        using (var q = Round(c, w)) g.DrawLines(q, p);
    }
    static void Oval(Graphics g, RectangleF r, float w, float al)
    {
        using (var b = new SolidBrush(Fade(Color.White, al))) g.FillEllipse(b, r);
        using (var p = new Pen(Grey(0.04, al), w)) g.DrawEllipse(p, r);
        if (r.Width > 30) using (var p = new Pen(Grey(0.04, al), w * 0.55f)) { var q = r; q.Inflate(0.6f, -1); q.Offset(1.1f, -0.8f); g.DrawEllipse(p, q); }
    }
    static float Width(string s, float size) { using (var p = new GraphicsPath()) { p.AddString(s, BubbleFor(s), (int)FontStyle.Bold, size, new PointF(0, 0), StringFormat.GenericTypographic); return p.GetBounds().Width; } }
    static void Text(Graphics g, string s, float x, float y, float size, Color c, Color? halo, float tilt)
    {
        if (string.IsNullOrEmpty(s) || c.A == 0) return;
        using (var p = new GraphicsPath())
        {
            p.AddString(s, BubbleFor(s), (int)FontStyle.Bold, size, new PointF(0, 0), StringFormat.GenericTypographic);
            var b = p.GetBounds(); var st = g.Save();
            g.TranslateTransform(x, y); g.RotateTransform(tilt * 57.3f); g.ScaleTransform(1, -1); g.TranslateTransform(-b.X - b.Width / 2, -b.Y - b.Height / 2);
            if (halo is Color h) using (var q = Round(Fade(h, c.A / 255.0 * 0.9), size * 0.2f)) g.DrawPath(q, p);
            using (var q = new SolidBrush(c)) g.FillPath(q, p);
            g.Restore(st);
        }
    }
    static void Shape(Graphics g, GraphicsPath p, Color c, Color halo) { using (var q = Round(halo, 2.4f)) g.DrawPath(q, p); using (var b = new SolidBrush(c)) g.FillPath(b, p); }
    static void Heart(Graphics g, float x, float y, float r, Color c, Color halo)
    {
        PointF Q(float a, float b) => new PointF(x + a * r, y + b * r);
        using (var p = new GraphicsPath()) { p.AddBezier(Q(0, -0.9f), Q(-1.5f, 0.1f), Q(-0.8f, 1.25f), Q(0, 0.5f)); p.AddBezier(Q(0, 0.5f), Q(0.8f, 1.25f), Q(1.5f, 0.1f), Q(0, -0.9f)); p.CloseFigure(); Shape(g, p, c, halo); }
    }
    static void Star(Graphics g, float x, float y, float r, Color c, Color halo)
    {
        using (var p = new GraphicsPath())
        {
            p.AddPolygon(Enumerable.Range(0, 10).Select(i => { double q = i / 10.0 * 2 * Math.PI + Math.PI / 2; float k = i % 2 == 0 ? r : r * 0.48f; return new PointF(x + Cos(q) * k, y + Sin(q) * k); }).ToArray());
            Shape(g, p, c, halo);
        }
    }
}
