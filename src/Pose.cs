using System;
using System.Runtime.InteropServices;
using static M;

enum Act { idle, walk, run, sit, loading, sleep, wake, leftPaw, rightPaw, bothPaws, drag, fall, purr, stretch, meow, roll, play, sing }
enum EyeMode { open = 0, happy = 1, closed = 2, dizzy = 3 }

static class Acts
{
    public static string Label(this Act a) => Lang.L("move." + a);
    /// Length of one play; null = lasts as long as the situation does.
    public static float? Duration(this Act a)
    {
        switch (a)
        {
            case Act.leftPaw: case Act.rightPaw: return 0.42f;
            case Act.bothPaws: return 0.90f;
            case Act.fall: return 2.6f;
            case Act.purr: return 2;
            case Act.stretch: return 1.3f;
            case Act.wake: return 0.9f;
            case Act.meow: return 1.1f;
            case Act.sing: return 4.2f;
            default: return null;
        }
    }
}

/// Joint positions in cat space: x forward, y left, z up. Plain floats only, so the springs can walk over the memory.
[StructLayout(LayoutKind.Sequential)]
struct Pose
{
    public V3 hip, chest, head, fl, fr, hl, hr, tailBase;
    public float headYaw, headPitch, headRoll, earBack, tailUp, tailCurl, tailSide, tailSideCurl, rollX, rollY, lift, hipR, chestR, eyeOpen, mouth, tuck, squash, tailWave;

    public static readonly Pose Rest = new Pose {
        hip = new V3(-17, 0, 33), chest = new V3(11, 0, 34), head = new V3(23, 0, 58), fl = new V3(13, 7, 5), fr = new V3(13, -7, 5), hl = new V3(-20, 7.5f, 5), hr = new V3(-20, -7.5f, 5), tailBase = new V3(-11, 0, 7),
        headPitch = 0.24f, tailUp = 0.98f, tailCurl = 0.135f, hipR = 14.5f, chestR = 13.5f, eyeOpen = 1, tailWave = 0.1f };
    static V3 All(float x) => new V3(x, x, x);
    /// How fast each joint follows its target, and how much it swings past (1 = not at all). Loose parts swing most.
    static readonly Pose Speed = new Pose {
        hip = All(1), chest = All(1), head = All(0.82f), fl = All(1.5f), fr = All(1.5f), hl = All(1.5f), hr = All(1.5f), tailBase = All(1),
        headYaw = 0.8f, headPitch = 0.8f, headRoll = 0.7f, earBack = 0.95f, tailUp = 0.55f, tailCurl = 0.42f, tailSide = 0.5f, tailSideCurl = 0.4f,
        rollX = 0.8f, rollY = 0.8f, lift = 1, hipR = 1, chestR = 1, eyeOpen = 2, mouth = 1.4f, tuck = 1.2f, squash = 1.05f, tailWave = 0.6f };
    static readonly Pose Calm = new Pose {
        hip = All(0.68f), chest = All(0.68f), head = All(0.55f), fl = All(1), fr = All(1), hl = All(1), hr = All(1), tailBase = All(1),
        headYaw = 0.6f, headPitch = 0.5f, headRoll = 0.5f, earBack = 0.35f, tailUp = 0.75f, tailCurl = 0.7f, tailSide = 0.5f, tailSideCurl = 0.55f,
        rollX = 0.8f, rollY = 1, lift = 0.8f, hipR = 0.6f, chestR = 0.6f, eyeOpen = 1, mouth = 0.7f, tuck = 1, squash = 0.27f, tailWave = 1 };

    /// Moves `a` towards `goal` as if every joint hung on a spring.
    public static unsafe void Spring(ref Pose a, ref Pose v, Pose goal, float rate, float dt)
    {
        int steps = Math.Max(1, (int)Math.Ceiling(dt * 240)); float h = dt / steps;
        Pose speed = Speed, calm = Calm;
        fixed (Pose* pa = &a, pv = &v)
        {
            float* x = (float*)pa, u = (float*)pv, g = (float*)&goal, s = (float*)&speed, c = (float*)&calm;
            for (int i = 0; i < sizeof(Pose) / 4; i++)
            {
                float w = rate * s[i];
                for (int n = 0; n < steps; n++) { u[i] = (u[i] + w * w * h * (g[i] - x[i])) / (1 + 2 * c[i] * w * h); x[i] += u[i] * h; }
            }
        }
    }
}

/// Turns "what the character is doing" into a pose, blending smoothly between moves.
sealed class Animator
{
    public Animal animal = Animal.fatBunny;
    public Act act = Act.idle;
    public float t, time;
    public Pose pose = Pose.Rest;
    Pose motion;                    // how fast every joint is moving
    public float turnRate, push;    // set by the follower: turning speed, and speeding up (+) or braking (-)
    public float heading = -2.3f;   // ground angle; 0 = right, -pi/2 = towards the viewer
    public float phase;             // walk / bunny-hop cycle
    public float gait = 1.3f;       // cycles per second, set by the follower
    public bool held;               // button still down: keep the paw on the ground
    public bool sprinting;          // true during dizzy-recovery dash (drives dust & sweat VFX)
    public float rollAngle, rollSpeed = 5, loudness = 0.7f;
    float blinkAt = 2, twitchAt = 3;
    public Plaything toys = Plaything.carrot, toy = Plaything.carrot;     // what it may play with, and the toy in use
    public float toyTime, toyShow;      // it pops in, and shrinks away when play stops

    // V4 secondary damped springs for Q弹 belly, sleeves, and mouth item inertia jiggle
    public float bellyLagX, bellyLagY, sleeveLag, mouthLag;
    float bellyVelX, bellyVelY, sleeveVel, mouthVel, prevLift, prevSquash;

    // V4 independent non-interrupting multi-quote bubble channel (0..1.55s)
    public const float SayDuration = 1.55f;
    public string sayText = null;
    public float sayT = 0;
    public int quoteIndex = 0;

    // V6 cursor semantic state & middle-click drop configuration
    public CursorKind cursorKind = CursorKind.normal;
    public bool minimalCursorBadge = false;
    public EggDrop eggDrop = EggDrop.originium;

    public static EggDrop ResolveEggDrop(EggDrop cfg)
    {
        if (cfg != EggDrop.random) return cfg;
        int k = (int)random(0, 3);
        return k == 0 ? EggDrop.originium : k == 1 ? EggDrop.orundum : EggDrop.sanity;
    }

    public bool finished => act.Duration() is float d && t >= d;

    public void Say(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        sayText = text;
        sayT = 0.001f;
        quoteIndex++;
    }

    public void jiggle(float impulse)
    {
        motion.squash = clamp(motion.squash + impulse, -6.5f, 6.5f);
        bellyVelX = clamp(bellyVelX - impulse * 7.5f, -45f, 45f);
        sleeveVel = clamp(sleeveVel - impulse * 9.0f, -55f, 55f);
        mouthVel = clamp(mouthVel + impulse * 6.0f, -40f, 40f);
    }

    public void play(Act a, bool restart = false)
    {
        if (a == act && !restart) return;
        if (act == Act.meow && a != Act.meow && sayT <= 0) sayText = null;
        // A juicy Q弹 squash-and-stretch kick sells every move transition.
        if (act == Act.run && (a == Act.idle || a == Act.walk) || act == Act.roll) { motion.squash -= 3.1f; bellyVelX += 24f; sleeveVel += 28f; }
        else if (a == Act.run) { motion.squash -= 2.0f; sleeveVel -= 22f; }
        else if (a == Act.walk && act == Act.idle) motion.squash += 1.0f;
        else if (a == Act.sit || a == Act.sleep) motion.squash -= 1.8f;
        else if (a == Act.meow || a == Act.purr) { motion.squash += 2.2f; mouthVel += 22f; }
        else if (a == Act.leftPaw || a == Act.rightPaw) { motion.squash += 2.2f; bellyVelX += 20f; sleeveVel += 26f; mouthVel += 28f; }
        else if (a == Act.bothPaws) { motion.squash += animal == Animal.fatBunny ? -3.4f : 2.8f; bellyVelX += 28f; sleeveVel += 34f; mouthVel += 34f; }
        else if (a == Act.fall) { motion.squash += 2.2f; bellyVelY += 26f; }
        else if (a == Act.stretch || a == Act.wake) motion.squash += 1.3f;
        else if (a == Act.sing) { motion.squash += 1.6f; mouthVel += 18f; }
        act = a; t = 0;
        if (a == Act.roll) rollAngle = 0;
        if (a == Act.play) toy = toys.Pick();
    }

    public void seek(float x)
    {
        t = x; toyTime = x; toyShow = act == Act.play ? 1 : 0; time = x; phase = x * gait; rollAngle = x * rollSpeed;
        pose = target(); motion = default;
        bellyLagX = bellyLagY = sleeveLag = mouthLag = 0;
        bellyVelX = bellyVelY = sleeveVel = mouthVel = 0;
        prevLift = pose.lift; prevSquash = pose.squash;
    }

    static void StepSpring(ref float x, ref float v, float goal, float wn, float zeta, float dt)
    {
        int steps = Math.Max(1, (int)Math.Ceiling(dt * 120)); float h = dt / steps;
        for (int i = 0; i < steps; i++)
        {
            v = (v + wn * wn * h * (goal - x)) / (1 + 2 * zeta * wn * h);
            x += v * h;
        }
    }

    public void step(float dt)
    {
        time += dt;
        // While the button is held, freeze taps at contact (or peak Originite hold for fatBunny middle-click).
        float holdAt = (animal == Animal.fatBunny && act == Act.bothPaws) ? 0.44f : 0.16f;
        if (held && (act == Act.leftPaw || act == Act.rightPaw || act == Act.bothPaws) && t > holdAt) t = holdAt; else t += dt;
        if (act.Duration() is float d && t > d) t = d;
        if (sayT > 0)
        {
            sayT += dt;
            if (sayT >= SayDuration) { sayT = 0; if (act != Act.meow) sayText = null; }
        }
        if (act == Act.play) toyTime = t;
        toyShow += ((act == Act.play ? 1 : 0) - toyShow) * (1 - (float)Math.Exp(-(act == Act.play ? 9 : 16) * dt));
        phase = frac(phase + gait * dt);
        if (act == Act.roll) rollAngle += rollSpeed * dt;
        if (time > blinkAt + 0.16f) blinkAt = time + (float)random(1.8, 4.5);
        if (time > twitchAt + 0.25f) twitchAt = time + (float)random(2.5, 6);
        float rate = 19;
        switch (act)
        {
            case Act.leftPaw: case Act.rightPaw: case Act.bothPaws: rate = 46; break;
            case Act.walk: case Act.run: case Act.drag: case Act.roll: rate = 34; break;
            case Act.sleep: case Act.sit: case Act.loading: rate = 11; break;
            case Act.play: rate = 24; break;
            case Act.sing: rate = 18; break;
        }
        // Whole-body rotations wrap, so unwind them before blending back.
        if (act != Act.roll && abs(pose.rollY) > PI) { pose.rollY = wrapAngle(pose.rollY); motion.rollY = 0; }
        var goal = target();
        float cdt = min(dt, 0.05f);
        Pose.Spring(ref pose, ref motion, goal, rate, cdt);
        if (act == Act.roll) { pose.rollY = goal.rollY; motion.rollY = 0; }
        pose.squash = clamp(pose.squash, -0.30f, 0.26f); pose.eyeOpen = clamp01(pose.eyeOpen); pose.mouth = max(0, pose.mouth); pose.tuck = clamp01(pose.tuck);
        pose.earBack = clamp(pose.earBack, -0.15f, 1);
        if (act != Act.roll) { pose.tailUp = max(-0.35f, pose.tailUp); pose.tailCurl = max(-0.12f, pose.tailCurl); }

        // Secondary damped springs for belly jiggle, wide sleeve inertia, and mouth item bobbing
        float liftVel = (pose.lift - prevLift) / max(cdt, 0.004f);
        float sqVel = (pose.squash - prevSquash) / max(cdt, 0.004f);
        prevLift = pose.lift; prevSquash = pose.squash;
        float bxGoal = clamp(-push * 2.6f - clamp(sqVel * 0.30f, -2.2f, 2.2f), -3.8f, 3.8f);
        float byGoal = clamp(-turnRate * 0.42f, -3.5f, 3.5f);
        float slGoal = clamp(-push * 3.8f - liftVel * 0.055f, -5.2f, 5.2f);
        float mlGoal = clamp(-liftVel * 0.045f + pose.mouth * 2.4f - pose.squash * 6.0f, -3.2f, 4.2f);
        StepSpring(ref bellyLagX, ref bellyVelX, bxGoal, 15.0f, 0.30f, cdt);
        StepSpring(ref bellyLagY, ref bellyVelY, byGoal, 14.0f, 0.32f, cdt);
        StepSpring(ref sleeveLag, ref sleeveVel, slGoal, 14.5f, 0.34f, cdt);
        StepSpring(ref mouthLag, ref mouthVel, mlGoal, 17.5f, 0.30f, cdt);
        bellyLagX = clamp(bellyLagX, -4.5f, 4.5f);
        bellyLagY = clamp(bellyLagY, -4.5f, 4.5f);
        sleeveLag = clamp(sleeveLag, -6.5f, 6.5f);
        mouthLag = clamp(mouthLag, -4.0f, 5.0f);
    }

    public EyeMode eyes
    {
        get
        {
            switch (act)
            {
                case Act.sleep: return t > 0.8f ? EyeMode.closed : EyeMode.open;
                case Act.purr: case Act.meow: case Act.sing: return EyeMode.happy;
                case Act.fall: return EyeMode.dizzy;
                case Act.play: return toy.Happy(t) ? EyeMode.happy : EyeMode.open;
                case Act.wake: return t < 0.55f ? EyeMode.closed : EyeMode.open;
                case Act.stretch: return t > 0.35f && t < 0.95f ? EyeMode.closed : EyeMode.open;
                default: return EyeMode.open;
            }
        }
    }
    /// Extra turn on top of the heading (spinning, turning while purring).
    public float spin => act == Act.purr ? smooth(t / 2) * 2 * PI : act == Act.fall ? smooth(t / 0.8f) * 4 * PI : 0;
    float viewSide => cos(heading) <= 0 ? 1 : -1;

    V3 foot(float p, float amp, float lift) {
        p = frac(p);
        if (p < 0.55f) { return new V3(amp * (1 - 2 * p / 0.55f), 0, 0); }
        float q = (p - 0.55f) / 0.45f;
        return new V3(amp * (-1 + 2 * smooth(q)), 0, lift * sin(PI * q));
    }

    Pose target() {
        var p = Pose.Rest;
        bool isFatBunny = animal == Animal.fatBunny;
        float breathe = sin(time * 2.4f);
        switch (act) {
        case Act.idle: case Act.purr: case Act.meow: case Act.leftPaw: case Act.rightPaw: case Act.bothPaws:
            p.head.z += breathe * 0.7f; p.chest.z += breathe * 0.4f; p.squash += breathe * 0.018f;
            p.tailUp += sin(time * 1.7f) * 0.14f; p.tailCurl += sin(time * 1.7f - 0.9f) * 0.1f; p.tailSide = sin(time * 1.1f) * 0.3f;
        break; case Act.walk: if (isFatBunny) bunnyHopWalk(ref p); else walk(ref p);
        break; case Act.run: if (isFatBunny) bunnyHopRun(ref p); else run(ref p);
        break; case Act.sit: sit(ref p);
        break; case Act.play: toy.Pose(ref p, t);
        break; case Act.sing:
            sit(ref p);
            float beat = sin(t * 7.2f), sway = sin(t * 3.6f);
            p.headRoll = sway * 0.22f;
            p.headPitch = 0.26f + abs(beat) * 0.12f;
            p.head.z += abs(beat) * 1.6f;
            p.chest.z += abs(beat) * 0.9f;
            p.earBack = 0.08f + max(0f, beat) * 0.24f;
            p.squash = beat * 0.055f;
            p.mouth = 0.22f + 0.68f * max(0f, sin(t * 7.2f + 0.45f));
            p.fl.z += max(0f, sin(t * 7.2f)) * 4.5f;
            p.fr.z += max(0f, sin(t * 7.2f + PI)) * 4.5f;
            p.tailSide = 0.75f + sway * 0.35f;
        break; case Act.loading:
            sit(ref p);
            p.headRoll = sin(time * 2.6f) * 0.2f; p.head.y = -sin(time * 2.6f) * 2.5f;
        break; case Act.sleep:
            if (t < 0.45f) { sit(ref p); } else { loaf(ref p); }
        break; case Act.wake:
            if (t < 0.12f) { loaf(ref p); } else if (t < 0.65f) { bow(ref p); }
        break; case Act.stretch: if (t < 1.1f) { bow(ref p); p.tailUp += sin(time * 6) * 0.1f; }
        break; case Act.drag:
            walk(ref p);
            V3 hl = p.hl, hr = p.hr;
            bow(ref p);
            p.hl = hl; p.hr = hr;
            p.hip = new V3(-13, 0, 35); p.chest = new V3(15, 0, 24); p.head = new V3(25, 0, 41);
            p.fl = new V3(32, 5, 7); p.fr = new V3(32, -5, 7);
        break; case Act.roll:
            p.hip = new V3(-6, 0, 21); p.chest = new V3(6, 0, 23); p.head = new V3(9, 0, 27); p.hipR = 18.5f; p.chestR = 18;
            p.fl = new V3(12, 5, 11); p.fr = new V3(12, -5, 11); p.hl = new V3(3, 7, 7); p.hr = new V3(3, -7, 7);
            p.headPitch = -0.7f; p.earBack = 0.8f; p.tuck = 1; p.tailBase = new V3(-13, 0, -4); p.tailUp = -1.2f; p.tailCurl = 0.62f; p.tailWave = 0;
            p.rollY = rollAngle;
        break; case Act.fall:
            p.tailUp = 0.5f;
            if (t < 0.8f) {
                run(ref p); p.head.z += 4;
            } else if (t < 2.15f) {
                float k = sin(time * 9) * 1.5f;
                p.rollX = PI * 0.9f; p.lift = 2;
                p.hip = new V3(-16, 0, 33); p.chest = new V3(12, 0, 34); p.head = new V3(34, 0, 37); p.headPitch = -0.85f; p.headYaw = 0.35f * viewSide;
                p.fl = new V3(14 + k, 8, 1); p.fr = new V3(10 - k, -8, 1); p.hl = new V3(-20 - k, 8, 1); p.hr = new V3(-16 + k, -8, 1);
                p.tailUp = 0; p.tailCurl = 0.02f;
            } else { loaf(ref p); p.head.z += 8; }
        break;
        }

        switch (act) {
        case Act.leftPaw: case Act.rightPaw: case Act.bothPaws:
            bool both = act == Act.bothPaws;
            if (isFatBunny && both)
            {
                // V5 video 1.6s->2.8s homage: dramatic mochi bonk flatten -> proud springy bounce lifting giant Originite Prime overhead!
                if (t < 0.16f)
                {
                    float bonk = sin(PI * clamp01(t / 0.16f));
                    p.squash = -0.26f * bonk;
                    p.hip.z -= 5.0f * bonk; p.chest.z -= 7.5f * bonk; p.head.z -= 9.5f * bonk;
                    p.headPitch = 0.24f - 0.42f * bonk; p.earBack = 0.72f * bonk;
                    p.fl = new V3(19, 8.5f, 4.5f); p.fr = new V3(19, -8.5f, 4.5f);
                }
                else
                {
                    float pop = smooth((t - 0.16f) / 0.14f) * (1f - smooth((t - 0.74f) / 0.16f));
                    float rebound = sin(min(1f, (t - 0.16f) / 0.18f) * PI) * 0.13f;
                    p.lift = 6.5f * pop;
                    p.squash = 0.08f * pop + rebound;
                    p.chest = new V3(11, 0, 34 + 4.5f * pop);
                    p.head = new V3(23, 0, 58 + 4.5f * pop);
                    p.headPitch = 0.26f + 0.14f * pop;
                    p.earBack = -0.10f * pop;
                    p.fl = new V3(21, 9.5f, 5 + 24 * pop);
                    p.fr = new V3(21, -9.5f, 5 + 24 * pop);
                }
            }
            else if (isFatBunny)
            {
                // Chubby full-body forward pounce slap with extra Q弹 jelly squish & cheeky head/mouth-item tilt!
                float hit = 0.085f;
                float sideSign = act == Act.leftPaw ? 1f : -1f;
                if (t < hit)
                {
                    p.lift = 7.0f;
                    p.squash = 0.11f;
                    p.chest += new V3(-3, sideSign * 2, 6);
                    p.head += new V3(-2, sideSign * 2, 6);
                    p.headPitch = 0.38f; p.headRoll = -sideSign * 0.10f;
                    var up = new V3(22, 0, 28);
                    if (act == Act.leftPaw) p.fl = up + new V3(1, 7, 2);
                    else p.fr = up + new V3(1, -7, 2);
                }
                else if (t < 0.31f)
                {
                    p.chest = new V3(17.5f, sideSign * 1.8f, 24);
                    p.head = new V3(29.5f, sideSign * 2.0f, 44);
                    p.headPitch = -0.02f; p.headRoll = sideSign * 0.13f;
                    if (act == Act.leftPaw) p.fl = new V3(34, 4.5f, 4.5f);
                    if (act == Act.rightPaw) p.fr = new V3(34, -4.5f, 4.5f);
                    p.tailUp = 1.55f; p.squash = -0.18f;
                }
            }
            else
            {
                float hit = 0.07f;
                if (t < hit) {   // lift the paw
                    var up = new V3(25, 0, 32);
                    p.squash = 0.07f;
                    if (both) { p.lift = 9; p.fl = up + new V3(4, 6, -6); p.fr = up + new V3(4, -6, -6); p.chest.z += 6; p.head += new V3(0, 0, 5); }
                    else {
                        p.chest += new V3(0, 0, 4); p.head += new V3(-2, 0, 4);
                        if (act == Act.leftPaw) { p.fl = up + new V3(0, 7, 0); } else { p.fr = up + new V3(0, -7, 0); }
                    }
                } else if (t < 0.3f) {   // and slap it down on the pointer
                    p.chest = new V3(16, 0, 26); p.head = new V3(28, 0, 45); p.headPitch = 0.05f;
                    if (both || act == Act.leftPaw) { p.fl = new V3(32, 4, 5); }
                    if (both || act == Act.rightPaw) { p.fr = new V3(32, -4, 5); }
                    p.tailUp = 1.5f; p.squash = both ? -0.15f : -0.10f;
                }
            }
        break; case Act.meow:
            float k = smooth(t / 0.12f) * (1 - smooth((t - 0.8f) / 0.25f));
            p.squash = 0.09f * k; p.headPitch = 0.24f + 0.3f * k; p.head.z += 3 * k; p.mouth = k; p.earBack = 0.35f * k;
        break; case Act.purr:
            p.head.y = sin(time * 40) * 0.5f; p.hip.y = -sin(time * 40) * 0.5f; p.headPitch = 0.22f; p.squash += sin(time * 15) * 0.04f;
            float f = phase * 1;
            p.fl += foot(f, 3, 4); p.hr += foot(f, 3, 4); p.fr += foot(f + 0.5f, 3, 4); p.hl += foot(f + 0.5f, 3, 4);
        break; default: break;
        }

        // At rest, look towards the person at the screen, and keep the resting tail on the visible side.
        float look = wrapAngle(-PI / 2 - heading);
        switch (act) {
        case Act.sit: case Act.loading: case Act.sleep: case Act.sing:
            p.headYaw = max(-0.5f, min(0.5f, look)) + (act == Act.sing ? sin(t * 3.6f) * 0.14f : 0f);
            p.tailSide *= viewSide; p.tailSideCurl *= viewSide;
        break; case Act.idle: p.headYaw = max(-0.25f, min(0.25f, look));
        break; default: break;
        }
        if (act == Act.idle || act == Act.walk || act == Act.run) {
            float lean = push * 6, bend = max(-1, min(1, turnRate * 0.09f));
            p.chest.x -= lean * 0.4f; p.head.x -= lean; p.head.z -= abs(lean) * 0.3f; p.hip.z -= max(0, -lean) * 0.6f; p.earBack += max(0, push) * 0.5f;
            p.tailUp -= push * 0.12f; p.tailSide -= bend * 0.8f; p.tailSideCurl -= bend * 0.05f;
            p.headYaw += bend * 0.35f; p.headRoll -= bend * 0.16f; p.head.y += bend * 3; p.hip.y -= bend * 2;
            p.squash += clamp(abs(bend) * 0.045f, 0, 0.05f) - clamp(abs(push) * 0.04f, 0, 0.05f);
        }
        if (act == Act.idle || act == Act.sit || act == Act.walk || act == Act.loading || act == Act.play) {
            if (time > blinkAt) { p.eyeOpen = 0; }
            if (time > twitchAt) { p.earBack += 0.3f; }
        }
        // V6 lightweight cursor semantic micro-motions
        if (act != Act.fall && act != Act.sleep && act != Act.roll && act != Act.play)
        {
            switch (cursorKind)
            {
                case CursorKind.hand:
                    p.earBack -= 0.14f; p.headPitch += 0.10f;
                    break;
                case CursorKind.no:
                    p.headYaw += sin(time * 16f) * 0.24f; p.earBack += 0.35f;
                    break;
                case CursorKind.resize:
                    p.squash -= 0.045f; p.earBack += 0.18f;
                    break;
                case CursorKind.help:
                    p.headRoll += 0.25f;
                    break;
            }
        }
        return p;
    }

    // Fat Bunny gentle bouncy hop gait (crouch -> energetic arc -> mochi landing squish)
    void bunnyHopWalk(ref Pose p)
    {
        float ph = frac(phase);
        float w = ph * 2 * PI;
        if (ph < 0.28f)
        {
            float c = sin(PI * ph / 0.28f);
            p.squash = -0.095f * c;
            p.hip.z -= 2.0f * c; p.chest.z -= 2.2f * c; p.head.z -= 1.8f * c;
            p.fl += new V3(-3.0f * c, 0, 0); p.fr += new V3(-3.0f * c, 0, 0);
            p.earBack = 0.14f * c;
        }
        else if (ph < 0.80f)
        {
            float q = (ph - 0.28f) / 0.52f, arc = sin(PI * q);
            p.lift = 10.5f * arc;
            p.squash = 0.085f * arc - 0.02f;
            p.chest.x += 2.6f * arc; p.head.x += 3.2f * arc; p.headPitch = 0.18f + 0.08f * arc;
            p.fl = new V3(19 + 5 * arc, 7, 5 + 8 * arc); p.fr = new V3(19 + 5 * arc, -7, 5 + 8 * arc);
            p.hl = new V3(-23 - 5 * arc, 7.5f, 5 + 6.5f * arc); p.hr = new V3(-23 - 5 * arc, -7.5f, 5 + 6.5f * arc);
            p.earBack = 0.15f + 0.22f * arc;
        }
        else
        {
            float l = sin(PI * (ph - 0.80f) / 0.20f);
            p.squash = -0.115f * l;
            p.hip.z -= 1.8f * l; p.chest.z -= 2.2f * l; p.head.z -= 2.4f * l;
            p.earBack = 0.18f * l;
        }
        p.headRoll = sin(w) * 0.055f;
        p.tailUp = 0.95f + sin(w) * 0.12f;
    }

    // Fat Bunny energetic sprint bound (deep crouch -> high airborne leap -> juicy Q弹 squash)
    void bunnyHopRun(ref Pose p)
    {
        float ph = frac(phase);
        float w = ph * 2 * PI;
        if (ph < 0.24f)
        {
            float c = sin(PI * ph / 0.24f);
            p.squash = -0.135f * c;
            p.hip = new V3(-19, 0, 29 - 3.2f * c); p.chest = new V3(11, 0, 30 - 3.8f * c); p.head = new V3(23, 0, 52 - 3.2f * c);
            p.fl = new V3(10, 6.5f, 5); p.fr = new V3(10, -6.5f, 5);
            p.earBack = 0.30f + 0.18f * c;
        }
        else if (ph < 0.78f)
        {
            float q = (ph - 0.24f) / 0.54f, arc = sin(PI * q);
            p.lift = 16.5f * arc;
            p.squash = 0.12f * arc - 0.02f;
            p.hip = new V3(-18 - 3 * arc, 0, 31 + 2 * arc); p.chest = new V3(15 + 4 * arc, 0, 33 + 1.5f * arc); p.head = new V3(28 + 4 * arc, 0, 54 + 1.5f * arc);
            p.headPitch = 0.12f;
            p.fl = new V3(22 + 8 * arc, 6.5f, 5 + 11 * arc); p.fr = new V3(22 + 8 * arc, -6.5f, 5 + 11 * arc);
            p.hl = new V3(-23 - 7 * arc, 7, 5 + 9 * arc); p.hr = new V3(-23 - 7 * arc, -7, 5 + 9 * arc);
            p.earBack = 0.45f + 0.28f * arc;
        }
        else
        {
            float l = sin(PI * (ph - 0.78f) / 0.22f);
            p.squash = -0.155f * l;
            p.hip = new V3(-17, 0, 29 - 3 * l); p.chest = new V3(13, 0, 29 - 3.5f * l); p.head = new V3(26, 0, 50 - 3.5f * l);
            p.fl = new V3(18, 6.5f, 5); p.fr = new V3(18, -6.5f, 5);
            p.earBack = 0.28f + 0.15f * l;
        }
        p.headRoll = sin(w) * 0.065f;
        p.hipR = 13.8f; p.chestR = 12.8f;
    }

    void walk(ref Pose p) {
        float a = 11, w = phase * 2 * PI;
        p.fl += foot(phase, a, 8); p.hr += foot(phase + 0.08f, a, 7); p.fr += foot(phase + 0.5f, a, 8); p.hl += foot(phase + 0.58f, a, 7);
        float bob = sin(w * 2) * 1.6f;
        p.hip.z += bob; p.chest.z -= bob * 0.6f; p.head.z -= bob * 0.5f; p.head.x += sin(w * 2 + 0.6f) * 0.9f;
        p.hip.y = sin(w) * 1.2f; p.chest.y = -sin(w) * 1;
        p.tailUp = 0.95f + sin(w * 2) * 0.07f; p.tailSide = sin(w) * 0.32f; p.tailCurl = 0.15f; p.tailWave = 0.14f; p.squash = sin(w * 2 + 0.5f) * 0.042f; p.headRoll = sin(w) * 0.045f;
    }
    void run(ref Pose p) {
        float w = phase * 2 * PI, s = sin(w), c = cos(w);
        p.hip = new V3(-18 - s * 4, 0, 29 + c * 4); p.chest = new V3(12 + s * 4, 0, 30 - c * 3); p.head = new V3(27 + s * 3, 0, 50 - c * 2.5f);
        p.lift = max(0, s) * 7;
        p.fl = new V3(14 + s * 20, 6, 5 + max(0, c) * 9); p.fr = new V3(14 + sin(w - 0.5f) * 20, -6, 5 + max(0, cos(w - 0.5f)) * 9);
        p.hl = new V3(-17 - s * 19, 6.5f, 5 + max(0, -c) * 7); p.hr = new V3(-17 - sin(w - 0.4f) * 19, -6.5f, 5 + max(0, -cos(w - 0.4f)) * 7);
        p.squash = s * 0.082f; p.tailUp = 0.6f + c * 0.2f; p.tailCurl = 0.07f + s * 0.05f; p.tailWave = 0.16f; p.earBack = 0.35f; p.hipR = 13.5f; p.chestR = 12.5f;
    }
    void sit(ref Pose p) {
        float b = sin(time * 2.1f);
        p.hip = new V3(-8, 0, 17); p.chest = new V3(4, 0, 38 + b * 0.5f); p.head = new V3(9, 0, 63 + b * 0.8f); p.hipR = 18.5f + b * 0.2f; p.chestR = 14.5f; p.squash = b * 0.016f;
        p.fl = new V3(12, 5, 5); p.fr = new V3(12, -5, 5); p.hl = new V3(5, 11, 5); p.hr = new V3(5, -11, 5);
        p.tailBase = new V3(-13, 0, -10); p.tailUp = -0.1f; p.tailCurl = 0.07f + max(0, sin(time * 1.3f)) * 0.09f;
        p.tailSide = 0.85f + sin(time * 0.9f) * 0.12f; p.tailSideCurl = 0.25f + sin(time * 0.9f - 0.8f) * 0.07f; p.tailWave = 0;
    }
    void loaf(ref Pose p) {
        float b = sin(time * 1.6f);
        p.hip = new V3(-12, 0, 15 + b * 0.5f); p.chest = new V3(6, 0, 14); p.head = new V3(17, 3, 20 + b * 0.5f); p.hipR = 16 + b * 0.5f; p.chestR = 14;
        p.fl = new V3(14, 7, 5); p.fr = new V3(14, -7, 5); p.hl = new V3(-6, 11, 5); p.hr = new V3(-6, -11, 5);
        p.headPitch = 0.1f; p.headRoll = 0.13f; p.tailBase = new V3(-13, 0, -9); p.tailUp = 0; p.tailCurl = 0; p.tailSide = 1; p.tailSideCurl = 0.42f; p.tailWave = 0;
    }
    void bow(ref Pose p) {
        p.hip = new V3(-14, 0, 37); p.chest = new V3(15, 0, 19); p.head = new V3(24, 0, 34); p.headPitch = 0.2f;
        p.fl = new V3(35, 6, 5); p.fr = new V3(35, -6, 5); p.tailUp = 1.2f; p.tailCurl = 0.1f;
    }
}
