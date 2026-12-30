using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static M;

[StructLayout(LayoutKind.Sequential)]
struct Prim             // one rounded bone, already projected to the screen
{
    public V4 a, b;     // x, y, depth, radius
    public V4 sh;       // shadow end points on the ground
    public V4 up;       // "back of the character" direction in view space, w = blend softness
    public V4 info;     // part, t0, t1, side / sub-group tag
}
[StructLayout(LayoutKind.Sequential)]
struct Uniforms
{
    public V4 view, headC, headF, headL, headU, fur, fur2, eye, pupil, outline, line, inner, acc, accent;
    public V4 p1;       // pattern, outline width, eye mode, eye open
    public V4 p2;       // mouth, spinner (-1 = none), nose, eye size
    public V4 p3;       // shadow alpha, pupil size, animal, mouthItem (0=carrot, 1=originium, 2=orundum, 3=sanity, 4=none)
}
enum Part
{
    body = 0, neck, head, foreleg, forelow, hindleg, hindlow, paw, ear, tail, acc, white, muzzle,
    coat = 13, coatLining = 14, coatBadge = 15, carrot = 16, carrotLeaf = 17, originium = 18
}

sealed class RigFrame
{
    public List<Prim> prims = new List<Prim>(85);
    public Uniforms u;
    public V2 head, earTop, paw;
    public List<V2[]> bones = new List<V2[]>();
}

/// Canvas: 240 x 220 units, ground point of the character at (120, 58), y up.
sealed class Rig
{
    public const float CanvasW = 240, CanvasH = 220, OriginX = 120, OriginY = 58;
    const float camS = 0.42f, camC = 0.9075f;       // camera looks down about 25 degrees
    public static V2 ProjectGround(float x, float y) => new V2(x, y * camS);

    readonly RigFrame o = new RigFrame();
    readonly Pose pose; readonly Animator anim; readonly float ch, sh, cx, sx, cy, sy; readonly bool rolling;
    V3 F, L, U; float hs;

    Rig(Pose p, float heading, Animator a)
    {
        pose = p; anim = a; ch = cos(heading); sh = sin(heading); cx = cos(p.rollX); sx = sin(p.rollX); cy = cos(p.rollY); sy = sin(p.rollY);
        rolling = abs(p.rollX) > 0.01f || abs(p.rollY) > 0.01f;
    }
    V3 Rot(V3 v) { if (!rolling) return v; var a = new V3(v.x * cy + v.z * sy, v.y, -v.x * sy + v.z * cy); return new V3(a.x, a.y * cx - a.z * sx, a.y * sx + a.z * cx); }
    V3 World(V3 q)
    {
        const float pivot = 23;
        q.z -= pivot; q = Rot(q); q.z += pivot;
        q.x *= 1 - pose.squash * 0.5f; q.y *= 1 - pose.squash * 0.5f; q.z = q.z * (1 + pose.squash) + pose.lift;
        return new V3(q.x * ch - q.y * sh, q.x * sh + q.y * ch, q.z);
    }
    V3 ViewDir(V3 d) { var q = Rot(d); var w = new V3(q.x * ch - q.y * sh, q.x * sh + q.y * ch, q.z); return new V3(w.x, w.y * camS + w.z * camC, -w.y * camC + w.z * camS); }
    static V3 Proj(V3 w) => new V3(w.x + OriginX, w.y * camS + w.z * camC + OriginY, -w.y * camC + w.z * camS);
    static V2 Ground(V3 w) => new V2(w.x + w.z * 0.24f + OriginX, (w.y - w.z * 0.02f) * camS + OriginY - 1);
    V2 Flat(V3 p) { var q = Proj(World(p)); return new V2(q.x, q.y); }
    V3 H(float f, float l, float u) => pose.head + (F * f + L * l + U * u) * hs;

    void Add(V3 a, float ra, V3 b, float rb, Part part, float k, V3? up = null, float t0 = 0, float t1 = 1, float side = 0)
    {
        V3 wa = World(a), wb = World(b); V2 ga = Ground(wa), gb = Ground(wb);
        o.prims.Add(new Prim { a = new V4(Proj(wa), ra), b = new V4(Proj(wb), rb), sh = new V4(ga.x, ga.y, gb.x, gb.y), up = new V4(ViewDir(up ?? new V3(0, 0, 1)), k), info = new V4((float)part, t0, t1, side) });
    }
    void Leg(V3 root, V3 paw, bool front)
    {
        var knee = V3.Mix(root, paw, 0.52f) + new V3(front ? -2 : 4, 0, 0); var foot = paw + new V3(3.2f, 0, 0);
        Add(root, front ? 8 : 9.4f, knee, 6.7f, front ? Part.foreleg : Part.hindleg, 6, t1: 0.5f);
        Add(knee, 6.7f, paw, 6, front ? Part.forelow : Part.hindlow, 4, t0: 0.5f);
        Add(paw, 6.2f, foot, 6, Part.paw, 2);
        o.bones.Add(new[] { Flat(root), Flat(knee), Flat(paw), Flat(foot) });
    }

    public static RigFrame Build(Pose pose, Style s, float heading, EyeMode eyes, float spinner, float time, float shadow = 1, Animator anim = null)
        => new Rig(pose, heading, anim).Run(s, eyes, spinner, time, shadow);

    RigFrame Run(Style s, EyeMode eyes, float spinner, float time, float shadow)
    {
        if (s.animal == Animal.fatBunny) return BuildFatBunny(s, eyes, spinner, time, shadow);

        // Torso
        var axis = (pose.chest - pose.hip).Unit;
        var dorsal = (new V3(-axis.z, 0, axis.x) + new V3(0, 0, 0.001f)).Unit;
        float hr = pose.hipR * s.chub, cr = pose.chestR * s.chub;
        Add(pose.hip, hr, pose.chest, cr, Part.body, 0, dorsal);

        // Head frame
        float cyaw = cos(pose.headYaw), syaw = sin(pose.headYaw), cp = cos(pose.headPitch), sp = sin(pose.headPitch), cr2 = cos(pose.headRoll), sr = sin(pose.headRoll);
        F = new V3(cyaw * cp, syaw * cp, sp); V3 L0 = new V3(-syaw, cyaw, 0), U0 = V3.Cross(F, L0);
        L = L0 * cr2 + U0 * sr; U = U0 * cr2 - L0 * sr; hs = s.head * 1.1f;
        var neckEnd = V3.Mix(pose.chest, pose.head, 0.6f);
        Add(pose.chest, cr * 0.92f, neckEnd, 13 * hs, Part.neck, 9, dorsal);
        float R = 19 * hs;
        Add(H(-1.5f, 0, 2), 18 * hs, H(3, 0, -3), 16 * hs, Part.head, 8, U);
        bool fox = s.animal == Animal.fox;
        if (fox || s.animal == Animal.dog) Add(H(8, 0, -6), 10 * hs, H(fox ? 23 : 19, 0, -7), (fox ? 3.2f : 7) * hs, Part.muzzle, 5, U);
        if (s.animal == Animal.bear) Add(H(8, 0, -6), 9 * hs, H(15, 0, -6), 7 * hs, Part.muzzle, 3, U);

        // Ears
        float e = s.ears, back = pose.earBack;
        foreach (float side in new[] { 1f, -1f })
        {
            if (s.animal == Animal.bunny)
            {
                float flop = 0.12f + back * 0.7f;
                V3 mid = H(-3 - 18 * flop, side * 9, 12 + 22 * e), tip = H(-4 - 46 * flop, side * (11 + 6 * flop), 10 + 46 * e * (1 - flop * 0.5f));
                Add(H(-1, side * 7, 11), 6, mid, 7.2f, Part.ear, 5, F, 0, 0.5f, side);
                Add(mid, 7.2f, tip, 3.6f, Part.ear, 3, F, 0.5f, 1, side);
            }
            else if (s.animal == Animal.bear) Add(H(-2, side * 12, 12), 7 * e, H(-3 - 4 * back, side * 14, 17), 7 * e, Part.ear, 2, F, side: side);
            else if (s.animal == Animal.dog)
            {
                Add(H(-2, side * 13, 12), 6, H(-3 - 6 * back, side * 20, 6), 7.5f * e, Part.ear, 3, F, t1: 0.5f, side: side);
                Add(H(-3 - 6 * back, side * 20, 6), 7.5f * e, H(-2 - 12 * back, side * 21, 6 - 15 * e), 6 * e, Part.ear, 2, F, t0: 0.5f, side: side);
            }
            else
            {   // Two bones, wide in the middle, for a leaf shape instead of a spike.
                float tall = (24 - 6 * back) * e * (1 - pose.tuck * 0.55f);
                V3 mid = H(-2.5f - 4 * back, side * (11 + 2 * back), 9 + tall * 0.5f), tip = H(-4 - 11 * back, side * (13 + 6 * back), 9 + tall);
                Add(H(-2, side * 9, 7), 10.5f, mid, 6.9f, Part.ear, 6, F, 0, 0.5f, side);
                Add(mid, 6.9f, tip, 1.5f + pose.tuck * 3, Part.ear, 5, F, 0.5f, 1, side);
            }
        }

        Leg(pose.chest + new V3(0, 6, -3), pose.fl, true); Leg(pose.chest + new V3(0, -6, -3), pose.fr, true);
        Leg(pose.hip + new V3(-1, 7, -3), pose.hl, false); Leg(pose.hip + new V3(-1, -7, -3), pose.hr, false);

        // Tail
        var tp = pose.hip + pose.tailBase; float el = pose.tailUp, sd = pose.tailSide;
        var tail = new List<V2> { Flat(pose.hip), Flat(tp) };
        if (s.animal == Animal.bunny || s.animal == Animal.bear)
        {
            var n = pose.hip + new V3(-hr * 0.95f, 0, 4);
            Add(n, 7 * s.tail, n + new V3(-1, 0, 1), 7 * s.tail, s.animal == Animal.bunny ? Part.white : Part.tail, 1);
        }
        else
        {
            const int n = 18; float seg = 60 * s.tail * (1 - pose.tuck * 0.55f) / n;
            float Rad(float t) => 5.2f - 2.2f * t + (s.fluff - 1) * 4.2f * sin(PI * min(1, 0.12f + t * 0.86f)) + (t == 0 ? 0.8f : 0);
            for (int i = 0; i < n; i++)
            {
                var q = tp + new V3(-cos(el) * cos(sd), cos(el) * sin(sd), sin(el)) * seg;
                if (!rolling) q.z = max(q.z, 4.5f);
                float t0 = (float)i / n, t1 = (float)(i + 1) / n;
                Add(tp, Rad(t0), q, Rad(t1), Part.tail, i == 0 ? 7 : 1.5f, new V3(-1, 0, 0), t0, t1);
                tp = q; tail.Add(Flat(q));
                // Curls more towards the tip, with a slow wave running down it.
                float w = (float)i / (n - 1), share = 7f / n * (0.55f + 0.9f * w);
                el += pose.tailCurl * 1.16f * share; sd += (pose.tailSideCurl + pose.tailWave * sin(time * 3.2f - w * 3.4f)) * share;
            }
        }

        // Accessories
        if (s.accessory == Accessory.collar || s.accessory == Accessory.bow)
        {
            V3 n = V3.Mix(pose.chest, pose.head, 0.42f), f = (pose.head - pose.chest).Unit, fw = (new V3(f.z, 0, -f.x) + new V3(0.001f, 0, 0)).Unit;
            float r = 12.6f * max(s.chub, hs); var prev = n + fw * (r * 0.9f);
            for (int i = 1; i <= 10; i++) { float a = i / 10f * 2 * PI; var q = n + (fw * (cos(a) * 0.9f) + new V3(0, 1, 0) * sin(a)) * r; Add(prev, 2.6f, q, 2.6f, Part.acc, 0); prev = q; }
            var c = n + fw * (r + 2.5f) - f;
            if (s.accessory == Accessory.collar) Add(c - f * 2.5f, 4, c - f * 3, 4, Part.white, 0);
            else
            {
                foreach (float y in new[] { 1f, -1f }) Add(c + new V3(0, y, 0), 1.6f, c + new V3(0, y * 8.5f, 0) + f * 0.5f, 5, Part.acc, 0);
                Add(c + fw * 2, 2.6f, c + fw * 2, 2.5f, Part.white, 0);
            }
        }
        else if (s.accessory == Accessory.santa)
        {
            float tilt = sin(time * 2) * 2; var prev = H(1, 12.5f, 14.5f);
            for (int i = 1; i <= 10; i++) { float a = i / 10f * 2 * PI; var q = H(1 + 10 * -sin(a), 12.5f * cos(a), 14.5f); Add(prev, 3.6f, q, 3.6f, Part.white, 0); prev = q; }
            Add(H(0, 0, 17), 11.5f, H(-5, 4, 33), 5.5f, Part.acc, 0);
            Add(H(-5, 4, 33), 5.5f, H(-12, 14 + tilt, 34), 2.6f, Part.acc, 1);
            Add(H(-13, 18 + tilt, 30), 4.8f, H(-13, 18 + tilt, 30.1f), 4.8f, Part.white, 0);
        }

        // Face frame, colours and switches for the shader
        var hc = Proj(World(H(1.2f, 0, 0))); var fur = Style.Vec(s.fur); float lum = fur.x * 0.3f + fur.y * 0.59f + fur.z * 0.11f;
        float Line(float x) => lum < 0.25f ? x + (1 - x) * 0.26f : x * 0.72f;
        o.u.headC = new V4(hc, R); o.u.headF = new V4(ViewDir(F), 0); o.u.headL = new V4(ViewDir(L), 0); o.u.headU = new V4(ViewDir(U), 0);
        o.u.fur = fur; o.u.fur2 = Style.Vec(s.fur2); o.u.eye = Style.Vec(s.eye); o.u.pupil = Style.Vec(s.pupil);
        o.u.outline = Style.Vec(s.outline); o.u.inner = Style.Vec(s.inner); o.u.acc = Style.Vec(s.accessoryColor); o.u.accent = Style.Vec(s.accent);
        o.u.line = new V4(Line(fur.x), Line(fur.y), Line(fur.z), 1);
        o.u.p1 = new V4((int)s.pattern, 3.4f * s.outlineWidth, (int)eyes, pose.eyeOpen);
        o.u.p2 = new V4(pose.mouth, spinner, s.nose ? 1 : 0, s.eyeSize);
        o.u.p3 = new V4(0.17f * shadow, s.pupilSize, (int)s.animal, 0);
        o.u.view.z = o.prims.Count; o.u.view.w = time;
        o.head = new V2(hc.x, hc.y); o.earTop = new V2(hc.x, max(Flat(H(-4, 13, 38)).y, Flat(H(-4, -13, 38)).y));
        o.paw = Flat(V3.Mix(pose.fl, pose.fr, clamp01((pose.fr.x - pose.fl.x) / 12 + 0.5f)) + new V3(5, 0, -4));
        o.bones.Add(tail.ToArray());
        o.bones.Add(new[] { Flat(pose.hip), Flat(V3.Mix(pose.hip, pose.chest, 0.5f)), Flat(pose.chest), Flat(neckEnd), Flat(pose.head) });
        o.bones.Add(new[] { Flat(pose.head), Flat(H(-2, 9, 14)), Flat(H(-4, 13, 36)) }); o.bones.Add(new[] { Flat(pose.head), Flat(H(-2, -9, 14)), Flat(H(-4, -13, 36)) });
        return o;
    }

    /// "Q弹大肥兔" (Animal.fatBunny) — V5 1:1 0-3s low-slung pear boulder silhouette, silky-smooth 360° bare torso,
    /// lower-draped Rhodes Island hooded jacket with dark-gold diamond shoulder patch, and 3 mouth items.
    RigFrame BuildFatBunny(Style s, EyeMode eyes, float spinner, float time, float shadow)
    {
        // Remap horizontal Pose deltas into V5 low-center-of-gravity pear boulder bunny anatomy
        V3 dHip = pose.hip - Pose.Rest.hip;
        V3 dChest = pose.chest - Pose.Rest.chest;
        V3 dHead = pose.head - Pose.Rest.head;
        V3 dFL = pose.fl - Pose.Rest.fl;
        V3 dFR = pose.fr - Pose.Rest.fr;
        V3 dHL = pose.hl - Pose.Rest.hl;
        V3 dHR = pose.hr - Pose.Rest.hr;

        // Secondary spring jiggle offsets (belly, sleeves, mouth item)
        float bx = anim?.bellyLagX ?? 0f;
        float by = anim?.bellyLagY ?? 0f;
        float sl = anim?.sleeveLag ?? 0f;
        float ml = anim?.mouthLag ?? 0f;

        float ch = clamp(s.chub, 0.8f, 1.45f);
        float chScale = ch / 1.15f;
        float tuck = pose.tuck;
        float sleepK = clamp01((-dChest.z - 5f) / 14f);
        float breathe = sin(time * 2.4f);

        // V5: Lower center of gravity, much fuller forward-protruding pear tummy, snug nestled head (zero tall neck!)
        // During Act.roll (tuck -> 1), compact the belly slightly back/inward and keep head proud so face never intersects tummy!
        V3 rump = new V3(-6.8f + dHip.x * 0.32f, dHip.y * 0.62f, max(15.5f, 22.0f + clamp(dHip.z, -9f, 8f) * 0.34f - sleepK * 2.4f));
        V3 belly = new V3(12.2f + dChest.x * 0.36f + bx * 0.55f - tuck * 3.4f, dChest.y * 0.62f + by * 0.65f, max(14.8f, 21.0f + clamp(dChest.z, -10f, 8f) * 0.36f - sleepK * 2.8f - abs(bx) * 0.12f));
        V3 chest = new V3(6.2f + dChest.x * 0.38f + bx * 0.25f - tuck * 1.4f, dChest.y * 0.64f + by * 0.35f, max(22.0f, 34.0f + clamp(dChest.z, -14f, 8f) * 0.40f - sleepK * 4.0f));
        V3 aHead = new V3(7.4f + dHead.x * 0.34f + tuck * 4.6f, dHead.y * 0.68f + by * 0.18f, max(30.5f, 45.8f + clamp(dHead.z, -18f, 8f) * 0.44f - sleepK * 6.0f - tuck * 6.2f));

        // Head orientation frame
        float pitch = clamp(pose.headPitch * (1f - tuck * 0.45f) - 0.10f, -0.52f, 0.65f);
        float cyaw = cos(pose.headYaw), syaw = sin(pose.headYaw), cp = cos(pitch), sp = sin(pitch), cr2 = cos(pose.headRoll), sr = sin(pose.headRoll);
        F = new V3(cyaw * cp, syaw * cp, sp); V3 L0 = new V3(-syaw, cyaw, 0), U0 = V3.Cross(F, L0);
        L = L0 * cr2 + U0 * sr; U = U0 * cr2 - L0 * sr;
        hs = clamp(s.head, 0.75f, 1.35f);
        V3 HA(float f, float l, float u) => aHead + (F * f + L * l + U * u) * hs;

        // ===== 1. SILKY-SMOOTH MONOTONIC PEAR/BOULDER BUNNY VOLUME (ZERO BACK LUMPS — p1 FIX!) =====
        bool bare = s.skin == BunnySkin.bare;
        float rollTight = 1f - tuck * 0.11f;
        float rCore = (21.4f + breathe * 0.32f) * chScale * rollTight;
        float rBelly = (24.6f + breathe * 0.55f + sleepK * 1.6f) * chScale * rollTight;
        float rChest = 19.6f * chScale * rollTight;
        V3 fwd = new V3(1, 0, 0.10f).Unit;

        // Single clean smooth lower pear volume (rump -> huge round bulging forward tummy)
        Add(rump, rCore, belly, rBelly, Part.body, 0, fwd, 0.0f, 0.5f, 0);
        // Concentric wide lower-tummy fullness tucked cleanly inside the pear curvature (k = 16, zero side bumps!)
        foreach (float side in new[] { 1f, -1f })
        {
            V3 wideBelly = V3.Mix(rump, belly, 0.62f) + new V3(0.5f, side * 8.4f * chScale, -1.6f);
            Add(wideBelly + new V3(-1.5f, 0, 0.8f), 20.6f * chScale, wideBelly + new V3(2.2f, 0, -0.4f), 20.2f * chScale, Part.body, 16, fwd, 0.05f, 0.45f, 0);
        }
        // Smooth dewlap / plush chest sloping monotonically right into the snug nestled bunny head (no neck pinch!)
        Add(V3.Mix(rump, belly, 0.48f) + new V3(0, 0, 6.5f), rCore * 0.94f, chest, rChest, Part.neck, 15, fwd, 0.15f, 0.50f, 0);
        Add(chest, rChest * 0.92f, aHead + new V3(-1.2f, 0, -3.0f), 16.4f * hs, Part.neck, 14, fwd, 0.25f, 0.55f, 0);

        // Single soft adorable warm-tan bunny nub tail at bottom-center rear (no protruding rump cheek lumps!)
        float tailR = (bare ? 4.8f : 4.0f) * clamp(s.tail, 0.5f, 1.6f);
        V3 tailBase = rump + new V3(-18.2f * chScale, 0, -9.8f);
        Add(tailBase, tailR, tailBase + new V3(-1.8f, 0, 1.2f), tailR * 0.92f, Part.tail, 3.2f, new V3(-1, 0, 0), 0, 1, 0);

        // Compact adorable rabbit head nestled snugly onto her plush dewlap (smooth single dome + subtle jaw/muzzle rounding)
        float R = 16.8f * hs;
        Add(HA(-1.6f, 0, 1.6f), 15.8f * hs, HA(2.6f, 0, -2.4f), 15.0f * hs, Part.head, 12, U);

        // Shorter, rounder dwarf-bunny ears tilted gently backward (matching v5_video_ref.png & p2!)
        float e = clamp(s.ears, 0.6f, 1.45f), back = pose.earBack;
        float earTall = (11.6f - 2.4f * back) * e * (1 - tuck * 0.5f);
        foreach (float side in new[] { 1f, -1f })
        {
            V3 eBase = HA(-1.4f, side * 9.4f, 10.4f);
            V3 eMid = HA(-2.4f - 3.0f * back, side * (10.6f + 1.4f * back), 11.0f + earTall * 0.56f);
            V3 eTip = HA(-3.5f - 5.4f * back, side * (11.2f + 2.0f * back), 11.0f + earTall);
            Add(eBase, 4.75f * hs, eMid, 4.65f * hs * min(1.2f, e), Part.ear, 2.2f, F, 0.0f, 0.55f, side);
            Add(eMid, 4.65f * hs * min(1.2f, e), eTip, 4.0f * hs * min(1.15f, e), Part.ear, 2.0f, F, 0.55f, 1.0f, side);
        }

        // Two tiny stubby tan front paws peeking snugly at the bottom-front curve of her huge round tummy
        V3 flPaw = new V3(25.2f + dFL.x * 0.72f, 13.6f * chScale + dFL.y * 0.5f, 3.8f + dFL.z * 0.85f);
        V3 frPaw = new V3(25.2f + dFR.x * 0.72f, -13.6f * chScale + dFR.y * 0.5f, 3.8f + dFR.z * 0.85f);
        V3 flRoot = belly + new V3(4.5f, 11.4f * chScale, -10.5f);
        V3 frRoot = belly + new V3(4.5f, -11.4f * chScale, -10.5f);
        if (tuck > 0.2f) { flPaw = V3.Mix(flPaw, belly + new V3(12, 8, -4), tuck); frPaw = V3.Mix(frPaw, belly + new V3(12, -8, -4), tuck); }
        Add(flRoot, 4.2f, flPaw, 4.2f, Part.foreleg, 2.5f, fwd, 0, 0.7f, 1);
        Add(flPaw, 4.2f, flPaw + new V3(2.2f, 0.3f, -0.3f), 3.9f, Part.paw, 1.2f, fwd, 0.7f, 1, 1);
        Add(frRoot, 4.2f, frPaw, 4.2f, Part.foreleg, 2.5f, fwd, 0, 0.7f, -1);
        Add(frPaw, 4.2f, frPaw + new V3(2.2f, -0.3f, -0.3f), 3.9f, Part.paw, 1.2f, fwd, 0.7f, 1, -1);

        // Two compact tucked hind paws (discreet under lower pear body at rest, lively when hopping/falling)
        V3 hlPaw = new V3(-11.0f + dHL.x * 0.38f, 14.0f * chScale + dHL.y * 0.4f, 4.2f + dHL.z * 0.68f);
        V3 hrPaw = new V3(-11.0f + dHR.x * 0.38f, -14.0f * chScale + dHR.y * 0.4f, 4.2f + dHR.z * 0.68f);
        Add(rump + new V3(-3, 10.5f * chScale, -9.5f), 4.8f, hlPaw, 4.2f, Part.hindleg, 3.0f, t0: 0, t1: 1, side: 1);
        Add(rump + new V3(-3, -10.5f * chScale, -9.5f), 4.8f, hrPaw, 4.2f, Part.hindleg, 3.0f, t0: 0, t1: 1, side: -1);

        // ===== 2. LOWER & FURTHER-BACK DRAPED RHODES ISLAND HOODED JACKET (BunnySkin.rhodes ONLY) =====
        if (!bare)
        {
            V3 cOrg = V3.Mix(rump, chest, 0.50f) - new V3(-0.3f, 0, 28.0f);
            float flare = (1.0f + (chScale - 1f) * 0.48f) * (1f - tuck * 0.30f);
            float sleeveSwing = sin(time * 2.4f) * 0.55f + clamp((dFL.x - dFR.x) * 0.14f, -3.5f, 3.5f) + sl * 0.75f;
            float sleeveLift = clamp((dFL.z + dFR.z) * 0.14f + max(0f, sl * 0.25f), 0f, 7.5f);
            V3 CP(float x, float y, float z) => cOrg + new V3(x, y * flare, max(2.2f, z - sleepK * 4.2f * clamp01(z / 42f)));

            // 2a. Bright Cyan Inner Hood Collar Arch — draped LOWER & FURTHER BACK so full cute brown head & ears sit cleanly ABOVE it!
            V3[] colPts = {
                CP(3.5f, -27.4f, 37.2f),
                CP(-3.8f, -24.6f, 44.2f),
                CP(-12.2f, -17.2f, 49.4f),
                CP(-17.8f, 0.0f, 51.2f),
                CP(-12.2f, 17.2f, 49.4f),
                CP(-3.8f, 24.6f, 44.2f),
                CP(3.5f, 27.4f, 37.2f),
            };
            for (int i = 0; i < colPts.Length - 1; i++)
                Add(colPts[i], 4.25f, colPts[i + 1], 4.25f, Part.coatLining, 4.0f, new V3(0, 0, 1), i / 6f, (i + 1) / 6f, 2);

            // 2b. Refined Narrow Bright Cyan Front Lapels framing her huge bulging round tummy
            foreach (float side in new[] { 1f, -1f })
            {
                V3 l0 = CP(3.5f, side * 27.4f, 37.2f);
                V3 l1 = CP(4.6f, side * 31.8f, 26.2f);
                V3 l2 = CP(4.4f, side * 33.4f, 15.2f);
                V3 l3 = CP(3.2f, side * 34.2f, 5.8f);
                Add(l0, 3.35f, l1, 3.35f, Part.coatLining, 3.6f, fwd, 0.0f, 0.35f, side);
                Add(l1, 3.35f, l2, 3.35f, Part.coatLining, 3.6f, fwd, 0.35f, 0.70f, side);
                Add(l2, 3.35f, l3, 3.30f, Part.coatLining, 3.4f, fwd, 0.70f, 1.0f, side);
            }

            // 2c. Heavy Dark Slate-Navy Rear Cape & Flared Coat Body (draped lower & further back!)
            Add(CP(-20.8f, 0, 38.2f), 14.8f, CP(-27.2f, 0, 24.8f), 13.6f, Part.coat, 7.5f, new V3(-1, 0, 0.2f), 0, 1, 0);
            Add(CP(-25.6f, -14.0f, 21.8f), 10.6f, CP(-26.4f, 0.0f, 23.6f), 11.2f, Part.coat, 7.5f, new V3(-1, 0, 0.1f), 0, 0.5f, 0);
            Add(CP(-26.4f, 0.0f, 23.6f), 11.2f, CP(-25.6f, 14.0f, 21.8f), 10.6f, Part.coat, 7.5f, new V3(-1, 0, 0.1f), 0.5f, 1, 0);
            foreach (float side in new[] { 1f, -1f })
            {
                Add(CP(-16.5f, side * 14.8f, 38.5f), 13.6f, CP(-22.8f, side * 22.0f, 20.8f), 14.6f, Part.coat, 7.5f, new V3(-0.7f, side * 0.7f, 0.2f), 0, 0.5f, 0);
                Add(CP(-22.8f, side * 22.0f, 20.8f), 14.6f, CP(-22.8f, side * 31.4f, 13.2f), 12.0f, Part.coat, 7.0f, new V3(-0.6f, side * 0.8f, 0.1f), 0.5f, 1, 0);
                Add(CP(-3.8f, side * 29.4f, 36.8f), 10.0f, CP(-1.8f, side * 35.6f, 21.0f), 10.8f, Part.coat, 6.5f, new V3(0.15f, side, 0.1f), 0, 0.5f, 0);
                Add(CP(-1.8f, side * 35.6f, 21.0f), 10.8f, CP(-0.8f, side * 38.0f, 10.8f), 9.0f, Part.coat, 6.0f, new V3(0.15f, side, 0.1f), 0.5f, 1, 0);
            }

            // 2d. Chunky Folded Dark Hood Draped Low Across Upper Back (Part.coat, side = 2)
            Add(CP(-28.0f, -14.8f, 41.6f), 10.4f, CP(-30.0f, 0.0f, 39.8f), 11.0f, Part.coat, 6.0f, new V3(-1, 0, 0.35f), 0, 0.5f, 2);
            Add(CP(-30.0f, 0.0f, 39.8f), 11.0f, CP(-28.0f, 14.8f, 41.6f), 10.4f, Part.coat, 6.0f, new V3(-1, 0, 0.35f), 0.5f, 1, 2);
            foreach (float side in new[] { 1f, -1f })
            {
                Add(CP(-26.8f, side * 14.2f, 42.0f), 10.0f, CP(-15.0f, side * 25.8f, 41.6f), 9.0f, Part.coat, 5.5f, new V3(-0.5f, side * 0.8f, 0.35f), 0, 0.5f, 2);
                Add(CP(-15.0f, side * 25.8f, 41.6f), 9.0f, CP(-3.8f, side * 29.8f, 37.8f), 7.8f, Part.coat, 5.0f, new V3(0.0f, side * 0.9f, 0.3f), 0.5f, 1, 2);
            }

            // 2e. Two Oversized Hanging Sleeves (Part.coat, side = ±1) + Chunky Cyan Cuffs resting low (Part.coatLining, side = ±3)
            V3 leftBadgeA = default, leftBadgeB = default, leftEmblemA = default, leftEmblemB = default;
            foreach (float side in new[] { 1f, -1f })
            {
                float sw = sleeveSwing * side + sl * 0.35f;
                V3 sTop = CP(-9.8f, side * 32.0f, 34.4f);
                V3 sMid = CP(-7.0f + sw * 0.6f, side * (40.4f + abs(sl) * 0.2f), 21.0f + sleeveLift * 0.5f);
                V3 sEnd = CP(-2.8f + sw, side * (44.8f + abs(sl) * 0.3f), 12.6f + sleeveLift);
                Add(sTop, 10.0f, sMid, 10.8f, Part.coat, 5.5f, new V3(0, side, 0.25f), 0, 0.5f, side);
                Add(sMid, 10.8f, sEnd, 10.0f, Part.coat, 5.5f, new V3(0, side, 0.2f), 0.5f, 1, side);

                // Bold Chunky Bright Cyan Cuff Band resting low at the bottom wrist opening
                V3 cuffF = CP(5.2f + sw, side * 47.0f, 6.4f + sleeveLift * 0.8f);
                V3 cuffB = CP(-9.4f + sw, side * 46.0f, 5.6f + sleeveLift * 0.8f);
                Add(cuffF, 5.6f, cuffB, 5.6f, Part.coatLining, 3.0f, new V3(0, side, 0.2f), 0, 1, side * 3);

                if (side > 0)
                {
                    // 2f. Crisp White Left-Sleeve Stripe (side = 1) + p2 Dark-Gold Rhodes Island Diamond Shoulder Patch RIGHT ABOVE IT (side = 2)!
                    V3 bMid = V3.Mix(sTop, sMid, 0.62f);
                    leftBadgeA = bMid + new V3(-1.8f, 9.7f, 0.2f);
                    leftBadgeB = bMid + new V3(5.6f, 9.9f, 0.6f);

                    V3 eMid = V3.Mix(sTop, sMid, 0.16f) + new V3(2.0f, 9.5f, 2.2f);
                    leftEmblemA = eMid + new V3(0.4f, 0.1f, 3.9f);
                    leftEmblemB = eMid + new V3(-0.4f, -0.1f, -3.9f);
                }
            }
            Add(leftBadgeA, 2.15f, leftBadgeB, 2.15f, Part.coatBadge, 0, new V3(0, 1, 0), 0, 1, 1);
            Add(leftEmblemA, 4.4f, leftEmblemB, 4.4f, Part.coatBadge, 0, new V3(0, 1, 0), 0, 1, 2);
        }

        // ===== 3. MOUTH ITEM SLOT (MouthItem.carrot | MouthItem.originium | MouthItem.orundum | MouthItem.sanity | MouthItem.none) =====
        float wiggle = sin(time * 7.5f) * (0.45f + pose.mouth * 2.2f) + pose.squash * 3.2f + by * 0.45f;
        float munch = pose.mouth * 1.6f + ml * 0.65f;
        if (s.mouthItem == MouthItem.carrot)
        {
            V3 carTop = HA(16.4f, 0, -2.0f + munch * 0.35f);
            V3 carMid = HA(21.2f + munch * 0.35f, wiggle * 0.35f, -8.4f + munch * 0.7f);
            V3 carBot = HA(22.6f + munch * 0.45f, wiggle * 0.42f, -11.2f + munch * 0.8f);
            Add(carTop, 2.9f * hs, carMid, 5.0f * hs, Part.carrot, 2.0f, F, 0.0f, 0.72f, 0);
            Add(carMid, 5.0f * hs, carBot, 3.6f * hs, Part.carrot, 3.2f, F, 0.72f, 1.0f, 0);

            V3 lRoot = HA(23.0f + munch * 0.45f, wiggle * 0.45f, -13.0f + munch * 0.8f);
            Add(lRoot, 1.75f * hs, HA(24.6f + munch * 0.45f, wiggle * 0.55f, -17.4f + munch * 0.8f), 2.25f * hs, Part.carrotLeaf, 1.2f, F, 0, 1, 0);
            Add(lRoot, 1.55f * hs, HA(23.6f + munch * 0.45f, 4.2f + wiggle * 0.55f, -16.2f + munch * 0.8f), 2.05f * hs, Part.carrotLeaf, 1.2f, F, 0, 1, 1);
            Add(lRoot, 1.55f * hs, HA(23.6f + munch * 0.45f, -4.2f + wiggle * 0.55f, -16.2f + munch * 0.8f), 2.05f * hs, Part.carrotLeaf, 1.2f, F, 0, 1, -1);
            o.bones.Add(new[] { Flat(carTop), Flat(carMid), Flat(carBot), Flat(lRoot) });
        }
        else if (s.mouthItem == MouthItem.originium)
        {
            // PRTS Originite Prime asymmetric multi-faceted translucent smoky-obsidian crystal clenched in her mouth!
            V3 oriC = HA(21.4f + munch * 0.35f, wiggle * 0.32f, -9.0f + munch * 0.65f);
            V3 oriAxis = (U * 0.98f - L * 0.16f).Unit * (7.8f * hs);
            Add(oriC + oriAxis, 10.6f * hs, oriC - oriAxis, 10.6f * hs, Part.originium, 0, F, 0, 1, 0);
            o.bones.Add(new[] { Flat(oriC + oriAxis), Flat(oriC), Flat(oriC - oriAxis) });
        }
        else if (s.mouthItem == MouthItem.orundum)
        {
            // PRTS Orundum (合成玉): 45-deg crimson prism + 4 brushed metallic electrodes + white double-diamond emblem!
            V3 oriC = HA(21.4f + munch * 0.35f, wiggle * 0.32f, -10.8f + munch * 0.65f);
            V3 oriAxis = (U * 0.98f - L * 0.16f).Unit * (7.2f * hs);
            Add(oriC + oriAxis, 10.2f * hs, oriC - oriAxis, 10.2f * hs, Part.originium, 0, F, 0, 1, 1);
            o.bones.Add(new[] { Flat(oriC + oriAxis), Flat(oriC), Flat(oriC - oriAxis) });
        }
        else if (s.mouthItem == MouthItem.sanity)
        {
            // PRTS 120ml Emergency Sanity Concentrate (应急理智浓缩液): charcoal tactical packet + molten amber ampoule + top-right silver nozzle!
            V3 oriC = HA(21.4f + munch * 0.35f, wiggle * 0.32f, -11.4f + munch * 0.65f);
            V3 oriAxis = (U * 0.99f - L * 0.14f).Unit * (7.2f * hs);
            Add(oriC + oriAxis, 10.1f * hs, oriC - oriAxis, 10.1f * hs, Part.originium, 0, F, 0, 1, 2);
            o.bones.Add(new[] { Flat(oriC + oriAxis), Flat(oriC), Flat(oriC - oriAxis) });
        }

        // ===== 4. UNIFORMS & OVERLAY ANCHORS =====
        var hc = Proj(World(HA(2.4f, 0, 0.5f)));
        var fur = Style.Vec(s.fur); float lum = fur.x * 0.3f + fur.y * 0.59f + fur.z * 0.11f;
        float Line(float x) => lum < 0.25f ? x + (1 - x) * 0.26f : x * 0.72f;
        o.u.headC = new V4(hc, R); o.u.headF = new V4(ViewDir(F), 0); o.u.headL = new V4(ViewDir(L), 0); o.u.headU = new V4(ViewDir(U), 0);
        o.u.fur = fur; o.u.fur2 = Style.Vec(s.fur2); o.u.eye = Style.Vec(s.eye); o.u.pupil = Style.Vec(s.pupil);
        o.u.outline = Style.Vec(s.outline); o.u.inner = Style.Vec(s.inner); o.u.acc = Style.Vec(s.accessoryColor); o.u.accent = Style.Vec(s.accent);
        o.u.line = new V4(Line(fur.x), Line(fur.y), Line(fur.z), 1);
        o.u.p1 = new V4((int)s.pattern, 3.4f * s.outlineWidth, (int)eyes, pose.eyeOpen);
        o.u.p2 = new V4(pose.mouth, spinner, s.nose ? 1 : 0, s.eyeSize);
        o.u.p3 = new V4(0.17f * shadow, s.pupilSize, (int)s.animal, (float)s.mouthItem);
        o.u.view.z = o.prims.Count; o.u.view.w = time;

        o.head = new V2(hc.x, hc.y);
        o.earTop = new V2(hc.x, max(Flat(HA(-4.4f, 11.0f, 11.2f + earTall + 3.8f)).y, Flat(HA(-4.4f, -11.0f, 11.2f + earTall + 3.8f)).y));
        o.paw = Flat(V3.Mix(flPaw, frPaw, clamp01((frPaw.x - flPaw.x) / 10 + 0.5f)) + new V3(4, 0, -2));

        // Bone visualization chains (for Studio "Bones" debug view)
        o.bones.Add(new[] { Flat(rump), Flat(belly), Flat(chest), Flat(aHead) });
        o.bones.Add(new[] { Flat(flRoot), Flat(flPaw) });
        o.bones.Add(new[] { Flat(frRoot), Flat(frPaw) });
        o.bones.Add(new[] { Flat(aHead), Flat(HA(-1.6f, 9.2f, 10.2f)), Flat(HA(-4.4f, 11.0f, 10.8f + earTall)) });
        o.bones.Add(new[] { Flat(aHead), Flat(HA(-1.6f, -9.2f, 10.2f)), Flat(HA(-4.4f, -11.0f, 10.8f + earTall)) });
        return o;
    }
}
