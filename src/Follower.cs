using System;
using System.Collections.Generic;
using System.Linq;
using static M;

struct P2 { public double x, y; public P2(double x, double y) { this.x = x; this.y = y; } }

/// One frame of mouse state. The live app reads it from Windows; the self-test feeds a script. y points up.
struct MouseSample
{
    public P2 p;
    public bool left, right, other;                     // currently held
    public int leftClicks, rightClicks, otherClicks;    // new presses since last frame
    public int x1Clicks, x2Clicks;                      // mouse side buttons (XButton1 / XButton2)
    public double scroll;
    public float? volume;                               // set when the volume just changed
    public bool busy, small, typed;
    public CursorKind cursorKind;
    public P2? tossedToy;                               // logical coords (y up) of desktop tossed toy when free
    public EggDrop eggDrop;
    public bool minimalCursorBadge;
    public bool suppressIdle;
}

/// Decides what the character does and where it stands. Position is the character's feet.
sealed class Follower
{
    public readonly Animator anim = new Animator();
    public P2 pos = new P2(400, 400);
    public double size = 1;             // points per rig unit
    public bool allowSleep = true;
    public Plaything toy = Plaything.none;      // what it plays with when nothing happens
    public double calm; double playFrom = 12, playFor = 14;   // calm: no mouse and no keyboard
    public double shrink = 1, idle, mouseRest, gap;
    public double shakeSensitivity = 1.0;       // 0.5..2.0 (higher = easier dizzy trigger)
    public bool occasionalBubbles = true;
    public Animal animal = Animal.fatBunny;
    public Func<string> pickQuote = null;
    public Act? cue;                    // set for the one frame where a move with a sound begins
    public P2? battedToy;               // set for 1 frame when the pet bats the desktop tossed toy (direction vector, y up)
    public bool chasingToy;             // true while chasing/playing with the desktop tossed toy
    P2? last, trail, downAt;            // trail: dragged behind the pointer like a leash, so it faces where it is going
    double velocity, scrollIdle = 9, dirX, runX, runStart, clock, cooldown, nextIdleFlavor = 9.5, sleepBias = 4, chaseSpeed, bubbleCooldown, toyBatCooldown;
    double nextToyBurstAt = 2.8, toyBurstClock;
    int toyBatsLeft;
    float wanted = -2.3f; bool dragging, catchingUp, returningFromToy;
    readonly List<(double at, double speed)> reversals = new List<(double, double)>();

    public void RescaleDpi(double oldS, double newS)
    {
        if (oldS <= 0 || newS <= 0 || Math.Abs(oldS - newS) < 1e-4) return;
        double r = oldS / newS;
        pos = new P2(pos.x * r, pos.y * r);
        if (last is P2 l) last = new P2(l.x * r, l.y * r);
        if (trail is P2 tr) trail = new P2(tr.x * r, tr.y * r);
        if (downAt is P2 d) downAt = new P2(d.x * r, d.y * r);
    }

    void MaybeBubble()
    {
        if (!occasionalBubbles || bubbleCooldown > 0 || pickQuote == null) return;
        string q = pickQuote();
        if (string.IsNullOrEmpty(q)) return;
        anim.Say(q);
        bubbleCooldown = random(8.5, 14.0);
    }

    public void step(double dt, MouseSample m)
    {
        anim.animal = animal;
        anim.cursorKind = m.cursorKind;
        anim.minimalCursorBadge = m.minimalCursorBadge;
        clock += dt; cooldown -= dt; bubbleCooldown -= dt; toyBatCooldown = Math.Max(0, toyBatCooldown - dt);
        cue = null; battedToy = null;
        var from = last ?? m.p; last = m.p;
        double dx = m.p.x - from.x, moved = hypot(dx, m.p.y - from.y), wasIdle = idle;
        bool mouseActive = moved > 0.5 || m.leftClicks + m.rightClicks + m.otherClicks + m.x1Clicks + m.x2Clicks > 0 || m.scroll != 0;
        if (mouseActive) mouseRest = 0; else mouseRest += dt;

        // Auto-transparent / semi-transparent avoidance states freeze idle progression (manual global opacity slider still allows idle).
        bool idleBlocked = m.suppressIdle || m.small || m.cursorKind == CursorKind.text || m.cursorKind == CursorKind.cross || m.cursorKind == CursorKind.custom;
        if (mouseActive || idleBlocked) idle = 0; else idle += dt;
        if (idle < wasIdle)
        {
            nextIdleFlavor = random(7.5, 12.5);
            sleepBias = random(0, 10);
            nextToyBurstAt = random(2.4, 3.4);
            toyBatsLeft = 0;
            toyBurstClock = 0;
        }
        if (idle == 0 || m.typed) { if (calm > 0) { playFrom = random(11, 14); playFor = random(12, 17); } calm = 0; } else calm += dt;

        double targetShrink = m.small ? 0.62
            : (m.cursorKind == CursorKind.text || m.cursorKind == CursorKind.cross) ? 0.74
            : m.cursorKind == CursorKind.custom ? 0.78
            : 1.0;
        shrink += (targetShrink - shrink) * (1 - Math.Exp(-12 * dt));
        double k = size * shrink; var act = anim.act;
        bool dizzy = act == Act.fall && !anim.finished;
        bool purring = act == Act.purr && !anim.finished;
        bool locked = dizzy || purring;

        // Shake: several quick left-right reversals. Speed tells petting from shaking.
        // Ignored while dizzy so mouse movement during stun never re-triggers or interrupts recovery.
        Act? shake = null;
        double sens = Math.Max(0.5, Math.Min(2.0, shakeSensitivity));
        if (dizzy)
        {
            reversals.Clear(); runX = 0;
        }
        else
        {
            double minStroke = 14.0 / Math.Sqrt(sens);
            if (dx != 0)
            {
                if (dx * dirX < 0)
                {
                    if (Math.Abs(runX) > minStroke && clock - runStart < 0.6) reversals.Add((clock, Math.Abs(runX) / Math.Max(0.01, clock - runStart)));
                    runX = 0; runStart = clock;
                }
                if (runX == 0) runStart = clock - dt;
                runX += dx; dirX = dx;
            }
            reversals.RemoveAll(r => clock - r.at > 1.3);
            if (reversals.Count >= 5 && cooldown <= 0 && !m.left)
            {
                shake = reversals.Average(r => r.speed) > (1100.0 / sens) ? Act.fall : Act.purr;
                reversals.Clear(); cooldown = 3;
            }
        }

        // Autonomous randomized bursts to chase & bat desktop tossed toys (1-2 bats per burst, then 5-18s rest so sit/sing/sleep breathe naturally).
        bool wasChasingToy = chasingToy;
        bool canToyNow = m.tossedToy is P2
            && !idleBlocked && !dizzy && !purring && !catchingUp && !returningFromToy && !dragging
            && !m.left && !m.right && !m.other && !m.typed
            && act != Act.sleep && act != Act.fall && act != Act.roll
            && shake == null
            && m.leftClicks == 0 && m.rightClicks == 0 && m.otherClicks == 0 && m.x1Clicks == 0 && m.x2Clicks == 0
            && m.scroll == 0 && m.volume == null;
        if (!canToyNow)
        {
            chasingToy = false;
            toyBatsLeft = 0;
            toyBurstClock = 0;
        }
        else if (chasingToy)
        {
            toyBurstClock += dt;
            if (toyBatsLeft <= 0 || toyBurstClock > 9.5)
            {
                chasingToy = false;
                toyBatsLeft = 0;
                toyBurstClock = 0;
                nextToyBurstAt = idle + random(5.0, 18.0);
            }
        }
        else if (idle >= nextToyBurstAt && act != Act.play && act != Act.sing && act != Act.stretch)
        {
            chasingToy = true;
            toyBatsLeft = random(0, 1) < 0.55 ? 1 : 2;
            toyBurstClock = 0;
        }
        P2 toyPt = m.tossedToy ?? default;

        // Leaving toy chase: sprint back if interrupted by user/click/translucent state, or calmly trot back if burst finished while idle.
        if (wasChasingToy && !chasingToy && !dizzy && !purring && !catchingUp)
        {
            var g0 = Rig.ProjectGround(cos(anim.heading) * 33, sin(anim.heading) * 33);
            double err0 = hypot(m.p.x - g0.x * k - pos.x, m.p.y - (g0.y * k - 1) - pos.y);
            if (err0 > 28 * k)
            {
                if (mouseActive || m.left || m.right || m.other || idleBlocked || m.volume != null)
                {
                    catchingUp = true; returningFromToy = false; chaseSpeed = 0;
                }
                else
                {
                    returningFromToy = true;
                }
            }
        }
        if (returningFromToy && (mouseActive || m.left || m.right || m.other || idleBlocked))
        {
            returningFromToy = false;
            var g0 = Rig.ProjectGround(cos(anim.heading) * 33, sin(anim.heading) * 33);
            double err0 = hypot(m.p.x - g0.x * k - pos.x, m.p.y - (g0.y * k - 1) - pos.y);
            if (err0 > 28 * k) { catchingUp = true; chaseSpeed = Math.Max(chaseSpeed, 360.0 * Math.Max(0.85, k)); }
        }

        // Where to look and stand: paws just behind the pointer (or behind the chased toy).
        P2 to = new P2(m.p.x - pos.x, m.p.y - pos.y); double dist = hypot(to.x, to.y);
        // Entering recovery from dizzy stun: if the pointer moved away, dash back at a natural capped sprint speed.
        if (act == Act.fall && anim.finished && !catchingUp)
        {
            var g0 = Rig.ProjectGround(cos(anim.heading) * 33, sin(anim.heading) * 33);
            double err0 = hypot(m.p.x - g0.x * k - pos.x, m.p.y - (g0.y * k - 1) - pos.y);
            if (err0 > 28 * k) { catchingUp = true; returningFromToy = false; chaseSpeed = 0; }
        }
        var tail = trail ?? m.p; double px = m.p.x - tail.x, py = m.p.y - tail.y, leash = hypot(px, py), reachLeash = 12 * k;
        trail = tail;
        if (catchingUp || returningFromToy)
        {
            if (catchingUp) { idle = 0; calm = 0; } else calm = 0;
            // Continuously aim directly from feet toward the live cursor across 360 degrees.
            if (dist > 1e-3) wanted = (float)Math.Atan2(to.y / 0.62, to.x);
        }
        else if (chasingToy)
        {
            calm = 0;
            double tx = toyPt.x - pos.x, ty = toyPt.y - pos.y;
            if (hypot(tx, ty) > 1e-3) wanted = (float)Math.Atan2(ty / 0.62, tx);
        }
        else if (leash > reachLeash)
        {
            trail = new P2(m.p.x - px / leash * reachLeash, m.p.y - py / leash * reachLeash);
            wanted = (float)Math.Atan2(py / 0.62, px);
        }
        // Settle facing the viewer, so the body never hides what the pointer is on for long.
        else if (idle > 0.35 && !m.left && act != Act.fall && act != Act.purr) wanted = cos(wanted) <= 0 ? -2.35f : -0.8f;

        if (!locked)
        {
            float turn = wrapAngle(wanted - anim.heading);
            // Turn around through the front, so the face stays in view.
            if (abs(turn) > 2.2f && sin(wanted) < 0.4f && sin(anim.heading + turn / 2) > 0.1f) turn -= turn > 0 ? 2 * PI : -2 * PI;
            float maxTurn = (float)dt * 15, now = clamp(turn * (float)(1 - Math.Exp(-18 * dt)), -maxTurn, maxTurn);
            anim.heading = wrapAngle(anim.heading + now);
            anim.turnRate += (now / (float)dt - anim.turnRate) * (float)(1 - Math.Exp(-20 * dt));
        }
        else anim.turnRate = 0;

        var g = Rig.ProjectGround(cos(anim.heading) * 33, sin(anim.heading) * 33);
        double ex = m.p.x - g.x * k - pos.x, ey = m.p.y - (g.y * k - 1) - pos.y, err = hypot(ex, ey), speed = 0;
        double toyDist = 0, toyErr = 0;
        gap = dist;

        if (dizzy)
        {
            // 100% stationary while dizzy — does not follow or glide until stun finishes.
            speed = 0;
        }
        else if (catchingUp)
        {
            // Natural capped sprint back to the cursor after dizzy recovery, with smooth exponential braking.
            double maxChase = 1020.0 * Math.Max(0.85, k);
            chaseSpeed += (maxChase - chaseSpeed) * (1 - Math.Exp(-9.5 * dt));
            double expStep = err * (1 - Math.Exp(-11.0 * dt));
            double stepDist = Math.Min(err, Math.Min(expStep, chaseSpeed * dt));
            if (err > 1e-6 && stepDist > 0)
            {
                pos.x += ex / err * stepDist;
                pos.y += ey / err * stepDist;
                speed = stepDist / dt;
            }
            if (err - stepDist < 24 * k)
            {
                catchingUp = false;
                chaseSpeed = 0;
                trail = m.p;
                anim.jiggle(-1.8f);
                MaybeBubble();
            }
        }
        else if (returningFromToy)
        {
            // Calm capped trot back to the resting cursor after finishing an idle toy-kick burst (never warps!).
            double maxReturn = 460.0 * Math.Max(0.85, k);
            double expStep = err * (1 - Math.Exp(-8.5 * dt));
            double stepDist = Math.Min(err, Math.Min(expStep, maxReturn * dt));
            if (err > 1e-6 && stepDist > 0)
            {
                pos.x += ex / err * stepDist;
                pos.y += ey / err * stepDist;
                speed = stepDist / dt;
            }
            if (err - stepDist < 22 * k)
            {
                returningFromToy = false;
                trail = m.p;
            }
        }
        else if (chasingToy)
        {
            double tx = toyPt.x - pos.x, ty = toyPt.y - pos.y;
            toyDist = hypot(tx, ty);
            double tex = toyPt.x - g.x * k - pos.x, tey = toyPt.y - (g.y * k - 1) - pos.y;
            toyErr = hypot(tex, tey);
            if (toyDist > 36 * k && toyErr > 1e-6)
            {
                double maxToyChase = 540.0 * Math.Max(0.85, k);
                double stepDist = Math.Min(toyErr, Math.Min(toyErr * (1 - Math.Exp(-8.5 * dt)), maxToyChase * dt));
                pos.x += tex / toyErr * stepDist;
                pos.y += tey / toyErr * stepDist;
                speed = stepDist / dt;
            }
        }
        else
        {
            // Busy purring: stay put, but gently glide along if the pointer leaves.
            double pullIn = purring ? Math.Max(0, 1 - 90 / Math.Max(err, 1)) : 1;
            if (pullIn > 0)
            {
                double f = (1 - Math.Exp(-(m.left ? 22.0 : 11.0) * dt)) * pullIn;
                pos.x += ex * f; pos.y += ey * f; speed = err * f / dt;
            }
        }

        double unit = speed / k;        // rig units per second
        double push = (unit - velocity) * (1 - Math.Exp(-9 * dt)); velocity += push;
        anim.push = clamp((float)(push / dt) / 2200, -1, 1);
        // Subtle Q弹 jelly squish on crisp braking or sharp turns (visual-only squash velocity)
        if (anim.push < -0.45f) anim.jiggle(anim.push * (float)dt * 3.8f);

        // Pick the move, most urgent first.
        void Hit(Act a) { anim.play(a, true); cue = a; }
        if (dizzy)
        {
            // Uninterruptible during Act.fall; clear input latch state so no stale drag leaks on recovery.
            anim.held = false;
            downAt = null;
            dragging = false;
            scrollIdle = 9;
        }
        else if (catchingUp)
        {
            // Keep 360-degree capped sprint back to the cursor even if the user clicks or drags (prevents post-dizzy/chase teleport!).
            anim.held = false;
            downAt = null;
            dragging = false;
            scrollIdle = 9;
            if (shake is Act s)
            {
                catchingUp = false; chaseSpeed = 0; returningFromToy = false; chasingToy = false;
                if (s == Act.fall) { anim.heading = cos(anim.heading) <= 0 ? -2.75f : -0.4f; wanted = anim.heading; }
                Hit(s);
                if (s == Act.purr) MaybeBubble();
            }
            else anim.play(Act.run);
        }
        else
        {
            anim.held = m.left || m.right || m.other;
            if (m.leftClicks > 0) downAt = m.p;
            if (!m.left) { downAt = null; dragging = false; } else if (downAt is P2 d && hypot(m.p.x - d.x, m.p.y - d.y) > 6) dragging = true;
            scrollIdle = m.scroll != 0 ? 0 : scrollIdle + dt;
            bool moving = unit > 26 || (!chasingToy && err > 9 * k);
            double sleepThreshold = (toy == Plaything.none ? 25.0 : 32.0) + sleepBias;
            if (shake is Act s)
            {
                catchingUp = false; chaseSpeed = 0; returningFromToy = false; chasingToy = false;
                if (s == Act.fall) { anim.heading = cos(anim.heading) <= 0 ? -2.75f : -0.4f; wanted = anim.heading; }
                Hit(s);
                if (s == Act.purr) MaybeBubble();
            }
            else if (m.leftClicks > 0) { returningFromToy = false; chasingToy = false; Hit(Act.leftPaw); if (random(0, 1) < 0.14) MaybeBubble(); }
            else if (m.rightClicks > 0) { returningFromToy = false; chasingToy = false; Hit(Act.rightPaw); if (random(0, 1) < 0.14) MaybeBubble(); }
            else if (m.otherClicks > 0)
            {
                returningFromToy = false; chasingToy = false;
                anim.eggDrop = Animator.ResolveEggDrop(m.eggDrop);
                Hit(Act.bothPaws);
                if (random(0, 1) < 0.18) MaybeBubble();
            }
            else if (m.x1Clicks > 0)
            {
                returningFromToy = false; chasingToy = false;
                Hit(Act.purr);
                MaybeBubble();
            }
            else if (m.x2Clicks > 0)
            {
                returningFromToy = false; chasingToy = false;
                anim.loudness = 0.85f;
                if (pickQuote != null) { string q = pickQuote(); if (!string.IsNullOrEmpty(q)) anim.sayText = q; }
                Hit(Act.meow);
            }
            else if (dragging) { returningFromToy = false; chasingToy = false; anim.play(Act.drag); }
            else if (m.volume is float v)
            {
                anim.loudness = v; bool again = act == Act.meow;
                if (pickQuote != null) { string q = pickQuote(); if (!string.IsNullOrEmpty(q)) anim.sayText = q; }
                Hit(Act.meow);
                if (again) anim.step(0.13f);        // already talking: skip the pop-in
            }
            else if (chasingToy)
            {
                if (toyDist <= 42 * k && toyBatCooldown <= 0 && (act.Duration() == null || anim.finished))
                {
                    double tx = toyPt.x - pos.x, ty = toyPt.y - pos.y, bn = Math.Max(hypot(tx, ty), 1e-3);
                    double ux = tx / bn, uy = ty / bn, jitter = random(-0.35, 0.35);
                    battedToy = new P2(ux * Math.Cos(jitter) - uy * Math.Sin(jitter), ux * Math.Sin(jitter) + uy * Math.Cos(jitter));
                    toyBatCooldown = random(1.3, 2.8);
                    toyBatsLeft = Math.Max(0, toyBatsLeft - 1);
                    if (toyBatsLeft == 0)
                    {
                        chasingToy = false;
                        toyBurstClock = 0;
                        nextToyBurstAt = idle + random(5.0, 18.0);
                        if (err > 28 * k) returningFromToy = true;
                    }
                    Hit(random(0, 1) < 0.5 ? Act.leftPaw : Act.rightPaw);
                    MaybeBubble();
                }
                else if (act.Duration() != null && !anim.finished) { }
                else if (unit > 26 || toyErr > 10 * k) anim.play(unit > 180 ? Act.run : Act.walk);
                else anim.play(Act.idle);
            }
            else if (returningFromToy)
            {
                if (act.Duration() != null && !anim.finished) { }
                else anim.play(unit > 190 ? Act.run : Act.walk);
            }
            else if (act.Duration() != null && !anim.finished
                && !(act == Act.sing && (moving || idleBlocked || mouseActive))
                && !(idleBlocked && act == Act.stretch)
                && !(moving && (act == Act.stretch || act == Act.wake) && dist > 70 * k)) { }
            else if (scrollIdle < 0.32 && (Math.Abs(m.scroll) > 0 || act == Act.roll)) { if (act != Act.roll) cue = Act.roll; anim.play(Act.roll); }
            else if (moving)
            {
                if (act == Act.sleep && anim.t > 3 && dist < 90 * k) anim.play(Act.wake);
                else anim.play(unit > (act == Act.run ? 190 : 260) ? Act.run : Act.walk);
            }
            else if (m.busy || m.cursorKind == CursorKind.busy) anim.play(Act.loading);
            else if (idleBlocked) anim.play(Act.idle);
            else if (act == Act.sleep && idle < 0.1) anim.play(Act.wake);
            else if (idle > sleepThreshold && allowSleep) anim.play(Act.sleep);
            else if (toy != Plaything.none && calm > playFrom)
            {
                anim.toys = toy;
                if (calm < playFrom + playFor) anim.play(Act.play); else { playFrom = calm + random(8, 14); playFor = random(12, 17); anim.play(Act.sit); }
            }
            else if (idle > 5.5)
            {
                if (idle > nextIdleFlavor)
                {
                    nextIdleFlavor = idle + random(8.5, 15.0);
                    anim.play(random(0, 1) < 0.56 ? Act.sing : Act.stretch, true);
                }
                else anim.play(Act.sit);
            }
            else anim.play(Act.idle);
        }

        anim.sprinting = catchingUp;
        anim.gait = anim.act == Act.run ? (float)Math.Min(3.4, Math.Max(2, unit / 120)) : (float)Math.Min(2.6, Math.Max(1.1, unit / 55));
        if (m.scroll != 0 && !dizzy) anim.rollSpeed = clamp((float)Math.Abs(m.scroll) * 1.1f + 4, 4, 16) * (m.scroll > 0 ? -1 : 1);
        anim.step((float)dt);
    }
    public void jump(P2 p) { pos = p; last = p; trail = null; catchingUp = false; returningFromToy = false; chaseSpeed = 0; chasingToy = false; toyBatsLeft = 0; toyBurstClock = 0; battedToy = null; toyBatCooldown = 0; mouseRest = 0; anim.sprinting = false; }
}
