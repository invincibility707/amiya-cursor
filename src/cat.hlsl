// Direct3D 11 HLSL GPU SDF shader — reference animals (0..5) + V6 Q弹大肥兔 (6: smooth 360° pear body, p2 rabbit mouth, Rhodes diamond patch, PRTS Originite Prime / Orundum / 120ml Sanity Potion).
struct Prim { float4 a, b, sh, up, info; };
struct U { float4 view, headC, headF, headL, headU, fur, fur2, eye, pupil, outline, lineC, inner, acc, accent, p1, p2, p3; };
cbuffer C0 : register(b0) { U u; };
cbuffer C1 : register(b1) { Prim pr[100]; };
float4 vs(uint i : SV_VertexID) : SV_Position { float2 p = float2(i & 2, (i << 1) & 2); return float4(p * 2 - 1, 0, 1); }

float cross2(float2 a, float2 b) { return a.x * b.y - a.y * b.x; }
// Exact distance to a capsule whose ends have different radii.
float cone(float2 p, float2 a, float2 b, float ra, float rb) {
    float2 ba = b - a; float l2 = dot(ba, ba), dr = ra - rb;
    if (l2 <= dr * dr + 1e-4) return min(length(p - a) - ra, length(p - b) - rb);
    float l = sqrt(l2); float2 d = ba / l, q = p - a; float2 w = float2(abs(cross2(d, q)), dot(d, q));
    float s = dr / l, c = sqrt(1 - s * s), k = dot(w, float2(-s, c));
    if (k < 0) return length(w) - ra;
    if (k > c * l) return length(w - float2(0, l)) - rb;
    return dot(w, float2(c, s)) - ra;
}
float smin(float a, float b, float k) { if (k < .01) return min(a, b); float h = max(k - abs(a - b), 0.0) / k; return min(a, b) - h * h * k * .25; }
float cover(float d, float aa) { return clamp(.5 - d / aa, 0.0, 1.0); }
float hash(float2 p) { return frac(sin(dot(p, float2(41.3, 289.1))) * 43758.5); }

// Exact sharp-faceted hexagonal crystal SDF matching PRTS Originite Prime (至纯源石).
float sdHexUnit(float2 q, float r) {
    const float3 k = float3(-0.8660254, 0.5, 0.57735027);
    q = abs(q);
    q -= 2.0 * min(dot(k.xy, q), 0.0) * k.xy;
    q -= float2(clamp(q.x, -k.z * r, k.z * r), r);
    return length(q) * sign(q.y);
}
float sdCrystal(float2 p, float2 c, float2 ax, float rad, out float2 uv) {
    float2 rv = float2(ax.y, -ax.x);
    float2 d = p - c;
    uv = float2(dot(d, rv), dot(d, ax)) / max(rad, 1e-3);
    // Exact 6-vertex asymmetric PRTS Originite Prime gem silhouette (CCW vertices -> right-hand outward normal (+e.y, -e.x))
    float2 v0 = float2( 0.21,  0.96);
    float2 v1 = float2(-0.55,  0.71);
    float2 v2 = float2(-0.91, -0.05);
    float2 v3 = float2(-0.25, -0.95);
    float2 v4 = float2( 0.66, -0.68);
    float2 v5 = float2( 0.92,  0.05);
    float2 e0 = v1 - v0, e1 = v2 - v1, e2 = v3 - v2, e3 = v4 - v3, e4 = v5 - v4, e5 = v0 - v5;
    float d0 = dot(uv - v0, normalize(float2(e0.y, -e0.x)));
    float d1 = dot(uv - v1, normalize(float2(e1.y, -e1.x)));
    float d2 = dot(uv - v2, normalize(float2(e2.y, -e2.x)));
    float d3 = dot(uv - v3, normalize(float2(e3.y, -e3.x)));
    float d4 = dot(uv - v4, normalize(float2(e4.y, -e4.x)));
    float d5 = dot(uv - v5, normalize(float2(e5.y, -e5.x)));
    return max(max(max(d0, d1), max(d2, d3)), max(d4, d5)) * rad;
}

// Sharp diamond SDF for the p2 dark-gold Rhodes Island left-sleeve shoulder patch.
float sdDiamond(float2 p, float2 c, float2 ax, float rad, out float2 uv) {
    float2 rv = float2(ax.y, -ax.x);
    float2 d = p - c;
    uv = float2(dot(d, rv), dot(d, ax)) / max(rad, 1e-3);
    // Slightly taller diamond matching p2 shoulder emblem
    return (abs(uv.x) * 1.24 + abs(uv.y) * 0.92 - 0.92) * rad;
}

// Compact 2D SDF helpers for PRTS mouth props (Orundum & 120ml Sanity Potion).
float sdBox2(float2 p, float2 b, float r) {
    float2 q = abs(p) - b + r;
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
}
float sdSeg2(float2 p, float2 a, float2 b) {
    float2 pa = p - a, ba = b - a;
    float h = clamp(dot(pa, ba) / max(dot(ba, ba), 1e-5), 0.0, 1.0);
    return length(pa - ba * h);
}

// PRTS Orundum (合成玉) SDF: 45-deg chamfered square prism + 4 protruding diagonal cylindrical electrodes.
float sdOrundum(float2 p, float2 c, float2 ax, float rad, out float2 uv) {
    float2 rv = float2(ax.y, -ax.x);
    float2 d = p - c;
    uv = float2(dot(d, rv), dot(d, ax)) / max(rad, 1e-3);
    float2 ruv = float2(uv.x + uv.y, -uv.x + uv.y) * 0.70710678;
    float dBody = sdBox2(ruv, float2(0.64, 0.64), 0.08);
    float2 ar = abs(ruv);
    float2 sr = ar.x > ar.y ? ar : ar.yx;
    float dCollar = sdSeg2(sr, float2(0.56, 0.0), float2(0.76, 0.0)) - 0.115;
    float dShaft = sdSeg2(sr, float2(0.72, 0.0), float2(1.02, 0.0)) - 0.070;
    return min(dBody, min(dCollar, dShaft)) * rad;
}

// Shade PRTS Orundum (合成玉): brushed steel electrodes, charcoal bezel, faceted crimson prism, recessed core & lower-left double-diamond seal.
float3 shadeOrundum(float2 uv, float frontDot, float t) {
    float2 ruv = float2(uv.x + uv.y, -uv.x + uv.y) * 0.70710678;
    float dBody = sdBox2(ruv, float2(0.64, 0.64), 0.08);
    float2 ar = abs(ruv);
    float2 sr = ar.x > ar.y ? ar : ar.yx;

    // 1. Brushed silver-steel diagonal electrodes (outside main diamond body)
    float rodW = sr.x < 0.76 ? 0.115 : 0.070;
    float cyl = clamp(1.0 - sr.y / max(rodW, 1e-3), 0.0, 1.0);
    float3 metalDark = float3(0.16, 0.18, 0.22);
    float3 metalMid = float3(0.52, 0.56, 0.63);
    float3 metalHi = float3(0.95, 0.97, 1.00);
    float3 rodCol = lerp(metalDark, metalMid, smoothstep(0.08, 0.58, cyl));
    rodCol = lerp(rodCol, metalHi, smoothstep(0.62, 0.94, cyl) * 0.90);
    // Collar step groove at sr.x == 0.75
    float stepRing = exp(-abs(sr.x - 0.75) * 28.0);
    rodCol *= lerp(1.0, 0.52, stepRing);
    float tipRim = smoothstep(0.92, 1.00, sr.x);
    rodCol = lerp(rodCol, metalHi, tipRim * 0.35);

    if (dBody > 0.0) return saturate(rodCol);

    // 2. Outer dark charcoal-gunmetal beveled frame
    float3 frameDark = float3(0.095, 0.105, 0.130);
    float3 frameHi = float3(0.245, 0.270, 0.320);
    float3 col = lerp(frameDark, frameHi, smoothstep(-0.35, 0.45, uv.y - uv.x * 0.25));
    float outerRim = smoothstep(-0.07, -0.01, dBody) * smoothstep(-0.2, 0.6, uv.y);
    col = lerp(col, float3(0.50, 0.54, 0.60), outerRim * 0.55);

    // 3. Faceted ruby-crimson crystalline prism interior
    float dRuby = sdBox2(ruv, float2(0.51, 0.51), 0.05);
    float rubyMask = smoothstep(0.03, -0.03, dRuby);
    float pulse = 0.93 + 0.07 * sin(t * 3.8);
    float3 rubyDeep = float3(0.32, 0.03, 0.05);
    float3 rubyMid = float3(0.80, 0.09, 0.12);
    float3 rubyHot = float3(1.00, 0.30, 0.21);
    float facetLight = clamp(0.48 + ruv.x * 0.42 + ruv.y * 0.36, 0.0, 1.0);
    float3 rubyCol = lerp(rubyDeep, rubyMid, smoothstep(0.08, 0.56, facetLight));
    rubyCol = lerp(rubyCol, rubyHot, smoothstep(0.48, 0.92, facetLight) * 0.85) * pulse;
    // Crisp internal bevel ridge lines
    float bevelEdge = exp(-abs(dRuby) * 26.0) * 0.55;
    rubyCol += float3(1.0, 0.65, 0.55) * bevelEdge * smoothstep(-0.2, 0.5, uv.y);

    // Central recessed dark-crimson square pit with glowing molten scarlet rim
    float dPit = sdBox2(ruv, float2(0.24, 0.24), 0.025);
    float pitMask = smoothstep(0.03, -0.03, dPit);
    float3 pitCol = lerp(float3(0.18, 0.02, 0.035), float3(0.58, 0.05, 0.08), smoothstep(-0.18, 0.22, ruv.x + ruv.y));
    rubyCol = lerp(rubyCol, pitCol, pitMask * 0.86);
    float pitGlow = exp(-abs(dPit) * 18.0) * 0.85;
    rubyCol += float3(1.0, 0.36, 0.24) * pitGlow;
    // Glossy specular slash across upper crimson facet
    float glassHi = smoothstep(0.20, 0.48, uv.y) * smoothstep(-0.08, 0.25, ruv.x) * (1.0 - pitMask * 0.5);
    rubyCol = lerp(rubyCol, float3(1.0, 0.88, 0.84), glassHi * 0.48);
    // Dark diagonal clamp strut across upper-left inner rim
    float clampBar = smoothstep(0.06, 0.01, abs(ruv.y - 0.34)) * smoothstep(0.48, 0.32, abs(ruv.x));
    rubyCol = lerp(rubyCol, float3(0.11, 0.12, 0.15), clampBar * 0.72);
    col = lerp(col, rubyCol, rubyMask);

    // 4. Signature luminous white + crimson double-diamond seal at lower-left corner!
    float frontVis = smoothstep(-0.35, 0.15, frontDot);
    float2 ed = ruv - float2(-0.40, 0.0);
    float eBox = max(abs(ed.x), abs(ed.y));
    float sealOuter = smoothstep(0.225, 0.195, eBox) * frontVis;
    float sealRing = smoothstep(0.160, 0.132, eBox) * smoothstep(0.082, 0.105, eBox) * frontVis;
    float sealCore = smoothstep(0.084, 0.056, eBox) * frontVis;
    float sealBorder = smoothstep(0.255, 0.225, eBox) * (1.0 - sealOuter) * frontVis;
    col = lerp(col, float3(0.10, 0.11, 0.14), sealBorder * 0.90);
    col = lerp(col, float3(0.99, 0.97, 0.96), sealOuter);
    col = lerp(col, float3(0.86, 0.14, 0.16), sealRing);
    col = lerp(col, float3(1.00, 0.96, 0.94), sealCore);

    return saturate(col);
}

// PRTS 120ml Emergency Sanity Concentrate (应急理智浓缩液) SDF: charcoal tactical packet with top-right bevel + protruding 45-deg silver ampoule nozzle.
float sdSanity(float2 p, float2 c, float2 ax, float rad, out float2 uv) {
    float2 rv = float2(ax.y, -ax.x);
    float2 d = p - c;
    uv = float2(dot(d, rv), dot(d, ax)) / max(rad, 1e-3);
    float dBox = sdBox2(uv - float2(-0.08, -0.06), float2(0.60, 0.74), 0.065);
    dBox = max(dBox, (uv.x + uv.y - 1.00) * 0.70710678);
    float2 da = uv - float2(0.10, 0.22);
    float2 auv = float2(da.x + da.y, -da.x + da.y) * 0.70710678;
    float dCollar = sdSeg2(auv, float2(0.30, 0.0), float2(0.58, 0.0)) - 0.135;
    float dTip = sdSeg2(auv, float2(0.54, 0.0), float2(0.88, 0.0)) - 0.082;
    return min(dBox, min(dCollar, dTip)) * rad;
}

// Shade PRTS 120ml Sanity Potion: worn matte charcoal pack, light-gray cutaway cradle, fiery amber-gold glass ampoule, silver nozzle, white 6-point medical star & 120ml bar.
float3 shadeSanity(float2 uv, float frontDot, float t) {
    float dBox = sdBox2(uv - float2(-0.08, -0.06), float2(0.60, 0.74), 0.065);
    dBox = max(dBox, (uv.x + uv.y - 1.00) * 0.70710678);
    float2 da = uv - float2(0.10, 0.22);
    float2 auv = float2(da.x + da.y, -da.x + da.y) * 0.70710678;

    // Helper metallic silver nozzle shading (reused for both protruding tip & collar inside cradle)
    float nozW = auv.x < 0.57 ? 0.135 : 0.082;
    float nozCyl = clamp(1.0 - abs(auv.y) / max(nozW, 1e-3), 0.0, 1.0);
    float3 nozCol = lerp(float3(0.22, 0.25, 0.30), float3(0.74, 0.78, 0.84), smoothstep(0.08, 0.65, nozCyl));
    nozCol = lerp(nozCol, float3(0.97, 0.98, 1.00), smoothstep(0.55, 0.90, nozCyl) * smoothstep(-0.02, 0.08, auv.y));
    float crimp = max(exp(-abs(auv.x - 0.38) * 32.0), exp(-abs(auv.x - 0.56) * 32.0));
    nozCol *= lerp(1.0, 0.45, crimp);

    if (dBox > 0.0) return saturate(nozCol);

    // 1. Matte charcoal-slate tactical package with worn cool-gray metallic perimeter scuffs
    float3 boxDark = float3(0.105, 0.120, 0.148);
    float3 boxMid = float3(0.195, 0.218, 0.255);
    float3 col = lerp(boxDark, boxMid, smoothstep(-0.55, 0.55, uv.y * 0.65 - uv.x * 0.45));
    float edgeWear = smoothstep(-0.085, -0.015, dBox);
    col = lerp(col, float3(0.50, 0.54, 0.60), edgeWear * (0.38 + 0.30 * smoothstep(-0.3, 0.5, uv.y - uv.x * 0.4)));

    // 2. Stepped upper-right shockproof cool light-gray cutaway tray cradling the ampoule
    float trayX = smoothstep(-0.14, -0.06, uv.x + (uv.y - 0.10) * 0.22);
    float trayY = smoothstep(-0.16, -0.08, uv.y + (uv.x - 0.12) * 0.15);
    float trayRim = smoothstep(0.47, 0.41, uv.x) * smoothstep(-0.72, -0.64, uv.y);
    float trayMask = trayX * trayY * (1.0 - (1.0 - trayRim) * smoothstep(0.35, -0.15, uv.y));
    float3 trayCol = lerp(float3(0.58, 0.62, 0.68), float3(0.84, 0.87, 0.91), smoothstep(-0.1, 0.5, uv.y - uv.x * 0.25));
    col = lerp(col, trayCol, trayMask * 0.92);

    // 3. 45-deg glass ampoule with pulsating molten gold-amber-crimson sanity liquid!
    float dVial = sdSeg2(auv, float2(-0.22, 0.0), float2(0.30, 0.0)) - 0.210;
    float pulse = 0.92 + 0.08 * sin(t * 4.6);
    // Warm orange-gold bloom spilling across the shockproof cradle
    float bloom = exp(-max(0.0, dVial) * 5.8) * 0.56 * pulse;
    col += float3(1.0, 0.48, 0.12) * bloom;

    float vialMask = smoothstep(0.025, -0.025, dVial);
    float rCore = length((auv - float2(-0.04, 0.0)) * float2(0.75, 1.15));
    float3 liqEdge = float3(0.44, 0.08, 0.025);
    float3 liqMid = float3(1.00, 0.43, 0.08);
    float3 liqCore = float3(1.00, 0.91, 0.56);
    float3 vialCol = lerp(liqCore, liqMid, smoothstep(0.04, 0.19, rCore));
    vialCol = lerp(vialCol, liqEdge, smoothstep(0.16, 0.30, rCore)) * pulse;
    // Crisp curved white glass specular reflection along upper-left wall of ampoule
    float glassSpec = smoothstep(0.055, 0.015, abs(auv.y - 0.105)) * smoothstep(-0.16, -0.02, auv.x) * smoothstep(0.26, 0.12, auv.x);
    vialCol = lerp(vialCol, float3(1.0, 0.99, 0.96), glassSpec * 0.88);
    col = lerp(col, vialCol, vialMask);

    // Metallic silver crimp collar seated on top of ampoule neck
    float dCollarIn = sdSeg2(auv, float2(0.30, 0.0), float2(0.58, 0.0)) - 0.135;
    col = lerp(col, nozCol, smoothstep(0.025, -0.020, dCollarIn));

    // 4. Crisp white 6-point Rhodes Island medical asterisk + bottom tactical 120ml markings (front-facing)
    float frontVis = smoothstep(-0.35, 0.15, frontDot);
    float2 sp = uv - float2(-0.36, -0.32);
    float2 s60 = float2(sp.x * 0.5 - sp.y * 0.8660254, sp.x * 0.8660254 + sp.y * 0.5);
    float2 s120 = float2(sp.x * 0.5 + sp.y * 0.8660254, -sp.x * 0.8660254 + sp.y * 0.5);
    float dStar = min(sdSeg2(sp, float2(0, -0.155), float2(0, 0.155)),
                  min(sdSeg2(s60, float2(0, -0.155), float2(0, 0.155)),
                      sdSeg2(s120, float2(0, -0.155), float2(0, 0.155)))) - 0.036;
    col = lerp(col, float3(0.97, 0.98, 1.00), smoothstep(0.022, -0.015, dStar) * frontVis);

    // Bottom-left tiny white spec box & bottom-right crisp 120ml tactical label bar
    float dSpec = sdBox2(uv - float2(-0.44, -0.63), float2(0.085, 0.072), 0.015);
    float dSpecIn = sdBox2(uv - float2(-0.44, -0.63), float2(0.042, 0.036), 0.008);
    col = lerp(col, float3(0.92, 0.94, 0.96), smoothstep(0.02, -0.015, dSpec) * frontVis * 0.90);
    col = lerp(col, float3(0.16, 0.18, 0.22), smoothstep(0.015, -0.01, dSpecIn) * frontVis * 0.85);

    float dLbl = sdBox2(uv - float2(0.19, -0.62), float2(0.22, 0.068), 0.02);
    float lblMask = smoothstep(0.022, -0.015, dLbl) * frontVis;
    float lblBar = smoothstep(-0.02, 0.02, sin((uv.x - 0.02) * 44.0)) * 0.22 + 0.78;
    float3 lblCol = uv.x > 0.29 ? float3(1.00, 0.66, 0.20) : float3(0.94, 0.96, 0.98) * lblBar;
    col = lerp(col, lblCol, lblMask * 0.92);

    return saturate(col);
}

// Shade 1:1 PRTS Originite Prime high-contrast cel-shaded chunky crystal with crisp solid black facet ink lines & broken ◇!
float3 shadeOriginium(float2 uv, float frontDot, float yawDot, float pitchDot, float t) {
    float yaw = clamp(yawDot, -0.80, 0.80);
    float pitch = clamp(pitchDot, -0.45, 0.45);
    float pulse = 0.91 + 0.09 * sin(t * 3.4);
    float2 persp = float2(yaw * 0.16, pitch * 0.09);

    // 1. High-contrast molten golden-amber striated interior core (shifts opposite persp for genuine 3D volume!)
    float2 uvCore = uv + persp * 0.78;
    float grad = clamp(0.46 + uvCore.x * 0.42 + uvCore.y * 0.34, 0.0, 1.0);
    float3 coreCol = lerp(float3(0.28, 0.09, 0.015), float3(0.92, 0.42, 0.05), smoothstep(0.05, 0.52, grad));
    coreCol = lerp(coreCol, float3(1.00, 0.88, 0.36), smoothstep(0.42, 0.95, grad) * 0.94);
    float st = sin(uvCore.x * 16.0 - uvCore.y * 22.0 + sin(uvCore.y * 12.0) * 0.85);
    coreCol = lerp(coreCol * 0.42, coreCol * 1.28, smoothstep(0.08, 0.56, st)) * pulse;

    // 2. Outer girdle & steeply raised front crown vertices (shifted slightly left/right with head turn to reveal chunky side walls!)
    float2 g0 = float2( 0.21,  0.96);
    float2 g1 = float2(-0.55,  0.71);
    float2 g2 = float2(-0.91, -0.05);
    float2 g3 = float2(-0.25, -0.95);
    float2 g4 = float2( 0.66, -0.68);
    float2 g5 = float2( 0.92,  0.05);
    float2 f0 = float2(-0.10,  0.60) - persp * 0.62;
    float2 f1 = float2( 0.54,  0.27) - persp * 0.62;
    float2 f2 = float2( 0.36, -0.52) - persp * 0.62;
    float2 f3 = float2(-0.21, -0.29) - persp * 0.62;
    float2 f4 = float2(-0.50,  0.14) - persp * 0.46;

    // Convex facet signed distances via CCW outward normals (+e.y, -e.x)
    float2 w0 = f3 - f0, w1 = f2 - f3, w2 = f1 - f2, w3 = f0 - f1;
    float dWin = max(max(dot(uv - f0, normalize(float2(w0.y, -w0.x))), dot(uv - f3, normalize(float2(w1.y, -w1.x)))),
                     max(dot(uv - f2, normalize(float2(w2.y, -w2.x))), dot(uv - f1, normalize(float2(w3.y, -w3.x)))));
    float winMask = smoothstep(0.035, -0.025, dWin);

    float2 b0 = f0 - g0, b1 = f1 - f0, b2 = g0 - f1;
    float dWhite = max(max(dot(uv - g0, normalize(float2(b0.y, -b0.x))), dot(uv - f0, normalize(float2(b1.y, -b1.x)))),
                       dot(uv - f1, normalize(float2(b2.y, -b2.x))));
    float whiteMask = smoothstep(0.03, -0.025, dWhite);

    float2 r0 = f1 - g0, r1 = g5 - f1, r2 = g0 - g5;
    float dRightBev = max(max(dot(uv - g0, normalize(float2(r0.y, -r0.x))), dot(uv - f1, normalize(float2(r1.y, -r1.x)))),
                          dot(uv - g5, normalize(float2(r2.y, -r2.x))));
    float rightBevMask = smoothstep(0.03, -0.025, dRightBev);

    // 3. Distinct high-contrast cel-shaded PRTS side facets (obsidian-indigo left + warm copper-obsidian lower/right!)
    float leftIndigo = smoothstep(-0.04, -0.52, uv.x) * smoothstep(0.55, -0.35, uv.y);
    float lowWarm = smoothstep(0.10, -0.55, uv.y) * smoothstep(-0.35, 0.55, uv.x);
    float3 col = lerp(float3(0.095, 0.112, 0.175), float3(0.195, 0.265, 0.435), leftIndigo * 0.85);
    col = lerp(col, float3(0.460, 0.215, 0.065), lowWarm * 0.78);
    // Crisp cel value step between upper-left and lower-left crystal planes
    float leftPlane = smoothstep(-0.02, 0.02, dot(uv - f4, normalize(float2(f3.y - f4.y, -(f3.x - f4.x)))));
    col *= lerp(0.76, 1.14, leftPlane * smoothstep(0.05, -0.25, uv.x));

    // 4. Tall tilted blazing golden-amber main window
    col = lerp(col, coreCol * lerp(0.88, 1.08, clamp(frontDot * 0.5 + 0.5, 0.0, 1.0)), winMask);

    // 5. High-contrast glowing broken orange-white square/diamond ring (◇) inside upper-center of main window
    float2 rc = (uv - persp * 0.50) - float2(0.14, 0.22);
    float2 rq = float2(rc.x * 0.8988 + rc.y * 0.4384, -rc.x * 0.4384 + rc.y * 0.8988);
    float dCenter = max(abs(rq.x), abs(rq.y));
    float dBox = abs(dCenter - 0.220) - 0.060;
    float gap = 1.0 - smoothstep(0.018, 0.048, 0.120 - length(rq - float2(0.220, -0.048)));
    float ringVis = smoothstep(-0.35, 0.15, frontDot);
    col = lerp(col, float3(0.24, 0.07, 0.02), smoothstep(0.160, 0.085, dCenter) * ringVis * 0.74 * winMask);
    col += float3(1.00, 0.44, 0.08) * exp(-max(0.0, dBox) * 8.2) * 0.92 * ringVis * winMask;
    col = lerp(col, float3(1.00, 0.99, 0.93), smoothstep(0.032, -0.018, dBox) * gap * ringVis * winMask);

    // 6. Iconic gleaming ice-white upper-right triangular bevel & cool steel-slate far-right bevel
    float3 whiteBevel = lerp(float3(0.68, 0.80, 0.92), float3(1.00, 1.00, 1.00), smoothstep(0.22, 0.86, uv.y + uv.x * 0.35));
    col = lerp(col, whiteBevel, whiteMask);
    float3 slateBevel = lerp(float3(0.14, 0.18, 0.26), float3(0.62, 0.74, 0.88), smoothstep(0.05, 0.80, uv.y));
    col = lerp(col, slateBevel, rightBevMask);

    // 7. Crisp solid anime black ink lines along ALL internal polyhedral facet ridges (matches DrawOriginium 1:1!)
    float dInk = min(min(sdSeg2(uv, f0, f1), sdSeg2(uv, f1, f2)), min(sdSeg2(uv, f2, f3), sdSeg2(uv, f3, f0)));
    dInk = min(dInk, min(min(sdSeg2(uv, g0, f0), sdSeg2(uv, g0, f1)), min(sdSeg2(uv, g1, f0), sdSeg2(uv, g5, f1))));
    dInk = min(dInk, min(min(sdSeg2(uv, f0, f4), sdSeg2(uv, f4, f3)), min(sdSeg2(uv, g2, f4), sdSeg2(uv, g3, f3))));
    dInk = min(dInk, sdSeg2(uv, g4, f2));
    float inkLine = smoothstep(0.068, 0.026, dInk);
    col = lerp(col, float3(0.082, 0.086, 0.114), inkLine * 0.94);

    return saturate(col);
}

// Shade p2 dark-gold Rhodes Island diamond shoulder patch (deep espresso center + muted warm-gold rim & crest).
float3 shadeShoulderPatch(float2 uv) {
    float md = abs(uv.x) * 1.24 + abs(uv.y) * 0.92;
    float3 darkFill = float3(0.20, 0.145, 0.105);
    float3 goldRim = float3(0.72, 0.56, 0.34);
    float3 goldCrest = float3(0.58, 0.44, 0.27);
    float rim = smoothstep(0.60, 0.72, md);
    // Subtle central Rhodes emblem silhouette inside the diamond
    float crest = smoothstep(0.32, 0.14, length(float2(uv.x * 1.3, (uv.y - 0.05) * 1.0)));
    float3 col = lerp(darkFill, goldCrest, crest * 0.65);
    col = lerp(col, goldRim, rim);
    return col;
}

// Dedicated multi-layer anime cel-shaded SDF renderer for V5 "Q弹大肥兔" (animal == 6).
float4 shadeAmiya(float2 at) {
    float s = u.view.x, aa = 1.25 / s;
    float2 p = float2(at.x, u.view.y - at.y) / s;
    int n = int(u.view.z);

    // Group-separated SDFs so coat/lining/badges/carrot/leaves/originium stay razor-crisp against the smooth bunny body
    float dBody = 1e3, dCoat = 1e3, dLin = 1e3, dBadge = 1e3, dCar = 1e3, dLeaf = 1e3, dOri = 1e3;
    float dCape = 1e3, dHood = 1e3, dSlvL = 1e3, dSlvR = 1e3;
    float dEarL = 1e3, dEarR = 1e3, dPaw = 1e3, dHead = 1e3;
    float S = 1e3, contact = 1e3;

    float bodyZ = -1e4, coatZ = -1e4, linZ = -1e4, badgeZ = -1e4, carZ = -1e4, leafZ = -1e4, oriZ = -1e4, headZ = -1e4;
    float capeZ = -1e4, hoodZ = -1e4, slvLZ = -1e4, slvRZ = -1e4, pawZ = -1e4;
    float bodyND = 1e3, coatND = 1e3, linND = 1e3, carND = 1e3, leafND = 1e3;
    float bodyNZ = -1e4, coatNZ = -1e4, linNZ = -1e4, carNZ = -1e4, leafNZ = -1e4, oriNZ = -1e4;
    int bodyW = 0, coatW = 0, linW = 0, badgeW = 0, carW = 0, leafW = 0, oriW = 0;
    int bodyN = 0, coatN = 0, linN = 0, carN = 0, leafN = 0;
    float bodyT = 0, coatT = 0, linT = 0, badgeT = 0, carT = 0, leafT = 0;
    float bodyNT = 0, coatNT = 0, linNT = 0, carNT = 0, leafNT = 0;
    float3 bodyNrm = float3(0, 0, 1), coatNrm = float3(0, 0, 1), linNrm = float3(0, 0, 1);
    float3 badgeNrm = float3(0, 0, 1), carNrm = float3(0, 0, 1), leafNrm = float3(0, 0, 1);
    // Continuous smooth-weighted normal accumulator for torso/neck/head (eliminates ALL p1 capsule-boundary bumps!)
    float3 bodyNrmSum = float3(0, 0, 0);
    float bodyWSum = 0.0;
    float2 oriUV = float2(0, 0), badgeUV = float2(0, 0);
    float oriFront = 1.0, oriKind = 0.0, badgeKind = 1.0;

    [loop] for (int i = 0; i < n; i++) {
        Prim q = pr[i];
        int part = int(q.info.x + 0.5);
        float side = q.info.w;

        if (part == 18) {
            // PRTS custom SDF mouth items (side=0: Originite Prime, side=1: Orundum, side=2: 120ml Sanity Potion)
            float2 oc = (q.a.xy + q.b.xy) * 0.5;
            float2 oa = q.a.xy - q.b.xy;
            float2 ax = oa / max(length(oa), 1e-3);
            float2 uv;
            float dc;
            if (side < 0.5) dc = sdCrystal(p, oc, ax, q.a.w, uv);
            else if (side < 1.5) dc = sdOrundum(p, oc, ax, q.a.w, uv);
            else dc = sdSanity(p, oc, ax, q.a.w, uv);
            float cz = (q.a.z + q.b.z) * 0.5;
            if (dc < dOri) { dOri = dc; oriW = i; oriUV = uv; oriFront = q.up.z; oriKind = side; oriNZ = cz; }
            if (dc < 0) {
                float rz = q.a.w * 1.15;
                float ch = sqrt(max(rz * rz - dot(p - oc, p - oc), 0.0));
                if (cz + ch > oriZ) oriZ = cz + ch;
            }
            continue;
        }

        if (part == 15) {
            // Left-sleeve badges (normal-culled when outer +Y face turns away from camera)
            if (q.up.z > 0.26) {
                float db;
                float2 buv = float2(0, 0);
                float bz = (q.a.z + q.b.z) * 0.5;
                if (side > 1.5) {
                    // p2 dark-gold Rhodes Island diamond shoulder patch
                    float2 oc = (q.a.xy + q.b.xy) * 0.5;
                    float2 oa = q.a.xy - q.b.xy;
                    float2 ax = oa / max(length(oa), 1e-3);
                    db = sdDiamond(p, oc, ax, q.a.w, buv);
                } else {
                    // Crisp white rectangular sleeve stripe
                    db = cone(p, q.a.xy, q.b.xy, q.a.w, q.b.w);
                }
                if (db < dBadge) { dBadge = db; badgeW = i; badgeKind = side; badgeUV = buv; }
                if (db < 0 && bz + 2.5 > badgeZ) { badgeZ = bz + 2.5; badgeW = i; badgeKind = side; badgeUV = buv; }
            }
            continue;
        }

        float d = cone(p, q.a.xy, q.b.xy, q.a.w, q.b.w);
        float2 ba = q.b.xy - q.a.xy; float t = clamp(dot(p - q.a.xy, ba) / max(dot(ba, ba), 1e-3), 0.0, 1.0);
        float r = lerp(q.a.w, q.b.w, t), z = lerp(q.a.z, q.b.z, t);

        float2 off = p - lerp(q.a.xy, q.b.xy, t);
        float d2 = dot(off, off);
        float h = d < 0 ? sqrt(max(r * r - d2, 0.0)) : 0.0;
        float zz = z + h;
        float3 n3 = float3(off, h) / max(sqrt(d2 + h * h), 1e-3);

        if (part <= 9 || part == 12) {
            dBody = smin(dBody, d, q.up.w);
            if (d < bodyND) { bodyND = d; bodyNZ = z; bodyN = i; bodyNT = t; }
            if (d < 0 && zz > bodyZ) { bodyZ = zz; bodyW = i; bodyT = t; bodyNrm = n3; }
            // Smooth-weighted normal across torso/neck/head eliminates ALL hard seam ridges on bare & clothed bunny!
            if (part <= 2) {
                float bw = exp(-max(d, -10.0) / 5.5);
                bodyNrmSum += n3 * bw;
                bodyWSum += bw;
            }
            if (part == 2) {
                dHead = min(dHead, d);
                if (d < 0 && zz > headZ) headZ = zz;
            }
            if (part == 8) { if (side > 0) dEarL = min(dEarL, d); else dEarR = min(dEarR, d); }
            if (part == 7) { dPaw = min(dPaw, d); if (d < 3.5) pawZ = max(pawZ, z + r * 0.5); }
        } else if (part == 13) {
            dCoat = smin(dCoat, d, q.up.w);
            if (d < coatND) { coatND = d; coatNZ = z; coatN = i; coatNT = t; }
            if (d < 0 && zz > coatZ) { coatZ = zz; coatW = i; coatT = t; coatNrm = n3; }
            if (abs(side) < 0.2) { dCape = smin(dCape, d, q.up.w); if (d < 3.0) capeZ = max(capeZ, zz); }
            else if (side > 1.5) { dHood = smin(dHood, d, q.up.w); if (d < 3.0) hoodZ = max(hoodZ, zz); }
            else if (side > 0.5) { dSlvL = smin(dSlvL, d, q.up.w); if (d < 3.0) slvLZ = max(slvLZ, zz); }
            else if (side < -0.5) { dSlvR = smin(dSlvR, d, q.up.w); if (d < 3.0) slvRZ = max(slvRZ, zz); }
        } else if (part == 14) {
            dLin = smin(dLin, d, q.up.w);
            if (d < linND) { linND = d; linNZ = z; linN = i; linNT = t; }
            if (d < 0 && zz > linZ) { linZ = zz; linW = i; linT = t; linNrm = n3; }
        } else if (part == 16) {
            dCar = smin(dCar, d, q.up.w);
            if (d < carND) { carND = d; carNZ = z; carN = i; carNT = t; }
            if (d < 0 && zz > carZ) { carZ = zz; carW = i; carT = t; carNrm = n3; }
        } else if (part == 17) {
            dLeaf = smin(dLeaf, d, q.up.w);
            if (d < leafND) { leafND = d; leafNZ = z; leafN = i; leafNT = t; }
            if (d < 0 && zz > leafZ) { leafZ = zz; leafW = i; leafT = t; leafNrm = n3; }
        }

        // Ground shadow (exclude floating badges/carrot/crystal)
        if (part < 15) {
            float2 gy = float2(1, 2.1);
            float ds = cone(p * gy, q.sh.xy * gy, q.sh.zw * gy, q.a.w * .82, q.b.w * .82);
            S = smin(S, ds, 6);
            if (part == 7 || (part == 14 && abs(side) > 2.5)) contact = min(contact, ds);
        }
    }

    // Fillet Z fallback
    if (dBody < 0 && bodyZ < -9e3) { bodyZ = bodyNZ; bodyW = bodyN; bodyT = bodyNT; }
    if (dCoat < 0 && coatZ < -9e3) { coatZ = coatNZ; coatW = coatN; coatT = coatNT; }
    if (dLin < 0 && linZ < -9e3) { linZ = linNZ; linW = linN; linT = linNT; }
    if (dCar < 0 && carZ < -9e3) { carZ = carNZ; carW = carN; carT = carNT; }
    if (dLeaf < 0 && leafZ < -9e3) { leafZ = leafNZ; leafW = leafN; leafT = leafNT; }
    if (dOri < 0 && oriZ < -9e3) { oriZ = oriNZ; }

    float D = min(dBody, min(min(dCoat, dLin), min(dBadge, min(min(dCar, dLeaf), dOri))));

    // Pick frontmost visible group (mouth items get clean front-hemisphere priority over bulging belly)
    float mouthBias = u.headF.z > -0.18 ? 6.5 : 0.0;
    int grp = 0; float best = -1e4;
    if (dBody < 0 && bodyZ > best) { best = bodyZ; grp = 0; }
    if (dCoat < 0 && coatZ > best) { best = coatZ; grp = 1; }
    if (dLin < 0 && (linZ + 1.4) > best) { best = linZ + 1.4; grp = 2; }
    if (dBadge < 0 && (badgeZ + 2.8) > best) { best = badgeZ + 2.8; grp = 3; }
    if (dCar < 0 && (carZ + 1.8 + mouthBias) > best) { best = carZ + 1.8 + mouthBias; grp = 4; }
    if (dLeaf < 0 && (leafZ + 1.5 + mouthBias) > best) { best = leafZ + 1.5 + mouthBias; grp = 5; }
    if (dOri < 0 && (oriZ + 2.2 + mouthBias) > best) { best = oriZ + 2.2 + mouthBias; grp = 6; }

    if (best < -9e3) {
        float md = dBody; grp = 0;
        if (dCoat < md) { md = dCoat; grp = 1; }
        if (dLin < md) { md = dLin; grp = 2; }
        if (dBadge < md) { md = dBadge; grp = 3; }
        if (dCar < md) { md = dCar; grp = 4; }
        if (dLeaf < md) { md = dLeaf; grp = 5; }
        if (dOri < md) { md = dOri; grp = 6; }
    }

    int win = grp == 0 ? bodyW : (grp == 1 ? coatW : (grp == 2 ? linW : (grp == 3 ? badgeW : (grp == 4 ? carW : (grp == 5 ? leafW : oriW)))));
    float wt = grp == 0 ? bodyT : (grp == 1 ? coatT : (grp == 2 ? linT : (grp == 3 ? badgeT : (grp == 4 ? carT : leafT))));
    float3 nrm = grp == 0 ? bodyNrm : (grp == 1 ? coatNrm : (grp == 2 ? linNrm : (grp == 3 ? badgeNrm : (grp == 4 ? carNrm : leafNrm))));
    Prim w = pr[win];
    int part = int(w.info.x + 0.5);
    float T = lerp(w.info.y, w.info.z, wt);

    float3 vF = u.headF.xyz, vL = u.headL.xyz, vU = u.headU.xyz;
    float2 hq = (p - u.headC.xy) / u.headC.w; float hh = 1 - dot(hq, hq);
    float3 hv = float3(hq, sqrt(max(hh, 0.0)));
    float f = dot(hv, vF), l = dot(hv, vL), uu = dot(hv, vU);

    float3 col = u.fur.rgb;
    float3 ink = u.outline.rgb;

    if (grp == 0) {
        // Use continuous smooth-weighted normal across the entire pear torso/neck/head (ZERO lumpy seams!)
        float3 sn = (part <= 2 && bodyWSum > 1e-4) ? normalize(bodyNrmSum) : nrm;
        float relY = (p.y - u.headC.y) / u.headC.w;

        if (part <= 2) {
            // Seamless 360° warm-tan back/crown -> plush cream front tummy/dewlap/lower-cheeks gradient
            float3 fwdDir = normalize(vF + float3(0, -0.20, 0));
            float frontFace = dot(sn, fwdDir);
            float bellyHeight = smoothstep(0.32, -0.72, relY);
            float bellyMask = smoothstep(-0.08, 0.44, frontFace) * bellyHeight * smoothstep(-0.92, -0.40, sn.y);
            // Smooth lower-cheek cream transition on the head sphere too
            float cheekCream = (hh > 0 && f > 0) ? (smoothstep(0.05, -0.52, uu) * smoothstep(0.08, 0.55, f) * 0.85) : 0.0;
            col = lerp(u.fur.rgb, u.fur2.rgb, saturate(max(bellyMask, cheekCream)));
            // Silky smooth cel shading driven ONLY by continuous normal `sn`
            col *= lerp(0.935, 1.03, smoothstep(-0.55, 0.45, sn.y * 0.72 + sn.z * 0.42));

            // Strictly dead-on back view ONLY (vF.z < -0.72): whisper-soft tiny bottom rump dimple (ZERO oblique p1 slash!)
            if (vF.z < -0.72 && relY < -1.25 && relY > -2.10) {
                float cx = abs((p.x - u.headC.x) / u.headC.w);
                float dimple = (1.0 - smoothstep(0.02, 0.09, cx)) * smoothstep(-1.25, -1.55, relY) * smoothstep(-2.10, -1.78, relY);
                float backOnly = smoothstep(-0.72, -0.88, vF.z);
                col = lerp(col, ink, dimple * backOnly * 0.26);
            }
        } else if (part == 8) {
            // Short rounded dwarf-bunny ears with soft peach-pink inner ear on front hemisphere
            col = u.fur.rgb * lerp(0.95, 1.03, smoothstep(-0.4, 0.4, nrm.y));
            float de = w.info.w > 0 ? dEarL : dEarR;
            float innerM = cover(de + 1.85, aa * 1.8) * smoothstep(0.05, 0.35, vF.z) * smoothstep(0.04, 0.30, T);
            col = lerp(col, u.inner.rgb, innerM);
        } else if (part == 7 || part == 3 || part == 5) {
            col = u.fur.rgb * lerp(0.90, 1.0, smoothstep(-0.5, 0.3, nrm.y));
        } else if (part == 9) {
            // Cute soft warm-tan bunny nub tail
            col = u.fur.rgb * lerp(0.93, 1.03, smoothstep(-0.3, 0.4, nrm.y));
        }

        // ===== p2 AUTHENTIC REAL RABBIT FACE (SOULFUL DUAL-GLINT EYES, PLUMP MUZZLE, WHISKERS, INVERTED-Y 人 MOUTH) =====
        // True 3D head-depth gate prevents eyes/muzzle/nose from bleeding onto the belly, neck, or back during Act.roll!
        bool headFront = (dHead < 1.8) && (headZ > -9e3) && (headZ >= bodyZ - 2.2) && (vF.z > -0.22);
        if (headFront && part <= 2 && hh > 0.025 && f > 0.24) {
            float es = .252 * u.p2.w, ex = .44;
            float2 e = float2(abs(l) - ex, uu - .13) / es;
            float fw = max(aa / u.headC.w / es * 1.1 / max(.3, abs(f)), .02);
            if (abs(l) < 1) {
                int mode = int(u.p1.z); float open = u.p1.w;
                if (mode == 0 && open < .25) mode = 2;
                if (mode == 0) {
                    float2 g = float2(e.x, e.y / lerp(.4, 1.0, open)); float r = length(g);
                    col = lerp(col, u.eye.rgb, cover(r - 1, fw));
                    col = lerp(col, u.pupil.rgb, cover(r - u.p3.y, fw));
                    // Main bright catchlight + subtle watery secondary glint (p2 soulful eyes!)
                    col = lerp(col, float3(1, 1, 1), cover(length(g - float2(-.26, .30)) - .29, fw));
                    col = lerp(col, float3(1, 1, 1), cover(length(g - float2(.27, -.26)) - .12, fw) * 0.65);
                } else if (mode == 3) {
                    float r = length(e), a = atan2(e.y, e.x) / 6.28318 * (l > 0 ? 1 : -1);
                    float sp = abs(frac(r * 2.1 - a - u.view.w * 1.5) - .5) * 2;
                    col = lerp(col, u.eye.rgb, cover(r - 1.08, fw) * smoothstep(.35, .6, sp));
                } else {
                    float sg = mode == 1 ? 1 : -1; float2 g = float2(e.x, (e.y * sg + .45));
                    float arc = max(abs(length(g) - 1) - .20, -(g.y - .25));
                    col = lerp(col, u.pupil.rgb, cover(arc, fw));
                }
            }
            float fa = aa / u.headC.w * 1.2;

            // Plump fluffy cream muzzle pads (嘴套) flanking the nose/mouth — visible in ALL 5 mouth modes!
            float muzShade = cover((length(float2(abs(l) - .145, uu + .225) / float2(.185, .13)) - 1) * .13, fa * 2.0);
            col = lerp(col, u.fur.rgb * 0.90, muzShade * 0.30);
            float muz = cover((length(float2(abs(l) - .145, uu + .185) / float2(.18, .125)) - 1) * .125, fa * 1.6);
            col = lerp(col, float3(.985, .955, .905), muz * 0.72);

            // Subtle fine rabbit whiskers (2 delicate wisps per cheek) — visible in ALL 5 mouth modes!
            if (abs(l) > .22 && abs(l) < .68 && uu < .02 && uu > -.35) {
                float wx = abs(l) - .23;
                float w1 = abs((uu + .130) + wx * 0.16) - 0.013;
                float w2 = abs((uu + .210) + wx * 0.28) - 0.013;
                float wFade = smoothstep(0.0, 0.05, wx) * smoothstep(0.42, 0.14, wx);
                col = lerp(col, u.lineC.rgb * 0.65, cover(min(w1, w2), fa * 1.1) * wFade * 0.58);
            }

            // Empty mouth mode (MouthItem.none == 4 -> u.p3.w > 3.5): authentic p2 inverted-Y (人/ㅅ) pouty bunny mouth + round chin!
            if (u.p3.w > 3.5) {
                float blush = cover((length(float2(abs(l) - .54, uu + .07) / float2(.16, .095)) - 1) * .095, fa * 2.4);
                col = lerp(col, lerp(u.inner.rgb, float3(0.98, 0.58, 0.60), 0.40), blush * 0.34);
                if (u.p2.x <= .05) {
                    // Soft round little cream chin underneath the 人 lip
                    float chin = cover((length(float2(l, uu + .320) / float2(.13, .08)) - 1) * .08, fa * 1.8);
                    col = lerp(col, float3(.97, .94, .89), chin * 0.58);
                    float chinUnder = cover((length(float2(l, uu + .385) / float2(.105, .038)) - 1) * .038, fa * 2.0);
                    col = lerp(col, u.lineC.rgb * 0.78, chinUnder * 0.38);

                    // Clean short vertical philtrum from nose cleft down to (-0.185)
                    float phil = max(abs(l) - 0.021, max(uu + 0.070, -(uu + 0.195)));
                    // Authentic downward-outward curving inverted-Y (人/ㅅ) pouty rabbit lip!
                    float lx = clamp(abs(l), 0.0, 0.205);
                    float yLip = -0.185 - 0.48 * lx - 1.10 * lx * lx;
                    float lipD = length(float2(abs(l) - lx, uu - yLip)) - 0.026;
                    col = lerp(col, u.pupil.rgb, cover(min(phil, lipD), fa) * 0.94);
                }
            }
            if (u.p2.x > .03) {
                float k = u.p2.x; float2 g = float2(l, uu + .29);
                float mth = max(length(g / float2(.20, .28 * k)) - 1, (g.y - .10 * k) / .18) * .18;
                col = lerp(col, float3(.68, .18, .22), cover(mth, fa));
                col = lerp(col, float3(.95, .52, .54), cover(max(mth, (length((g + float2(0, .18 * k)) / float2(.12, .11)) - 1) * .11), fa));
            }
            if (u.p2.y >= 0) {
                float2 g = float2(l, uu - .54); float r = length(g), a = atan2(g.x, g.y) / 6.28318;
                float cell = floor(a * 8 + .5), ca = cell / 8 * 6.28318; float2 c = float2(sin(ca), cos(ca)) * .155;
                float on = frac(cell / 8 - u.p2.y);
                col = lerp(col, float3(.12, .12, .14), cover(length(g - c) - .036, fa) * lerp(.15, 1.0, on * on) * step(r, .3));
            }
        }
        // Tiny cute V/T bunny nose sitting right atop the philtrum & muzzle pads
        if (u.p2.z > 0 && headFront && part <= 2 && vF.z > -0.18 && hh > 0.015 && f > 0.20) {
            float2 c = u.headC.xy + (vF.xy * .94 - vU.xy * .06) * u.headC.w;
            float2 g = (p - c) / u.headC.w;
            // Subtle V-shaped rabbit nose silhouette
            float noseW = lerp(.088, .036, smoothstep(.03, -.045, g.y)) * max(.55, abs(vF.z));
            float noseD = (length(float2(g.x / noseW, g.y / .048)) - 1.0) * .048;
            float3 nc = lerp(u.inner.rgb, float3(.48, .31, .28), 0.48);
            col = lerp(col, nc, cover(noseD, aa / u.headC.w));
        }
    } else if (grp == 1) {
        // Dark slate-navy Rhodes Island jacket — crisp flat anime 2D cel look
        float cel = lerp(0.95, 1.04, smoothstep(-0.25, 0.35, nrm.y * 0.55 + nrm.z * 0.35));
        col = u.acc.rgb * cel;
    } else if (grp == 2) {
        // Bright cyan Rhodes Island inner hood collar, refined open lapels & chunky sleeve cuffs
        float cel = lerp(0.95, 1.03, smoothstep(-0.25, 0.4, nrm.y * 0.5 + nrm.z * 0.4));
        col = u.accent.rgb * cel;
    } else if (grp == 3) {
        // Left-sleeve badges: crisp white stripe (side=1) OR p2 dark-gold Rhodes Island diamond shoulder patch (side=2)
        col = badgeKind > 1.5 ? shadeShoulderPatch(badgeUV) : float3(0.97, 0.98, 0.99);
    } else if (grp == 4) {
        // Juicy warm orange carrot with subtle cel shade + 2 cute horizontal carrot grooves
        float3 baseOrg = float3(0.945, 0.490, 0.212);
        float3 shadeOrg = float3(0.835, 0.365, 0.130);
        col = lerp(shadeOrg, baseOrg, smoothstep(-0.25, 0.22, nrm.y * 0.6 + nrm.z * 0.5));
        float hi = smoothstep(0.62, 0.85, dot(nrm, normalize(float3(-0.35, 0.55, 0.75))));
        col = lerp(col, float3(1.0, 0.76, 0.48), hi * 0.35);
        float g1 = (1.0 - smoothstep(0.03, 0.08, abs(T - 0.38))) * step(-0.2, nrm.x);
        float g2 = (1.0 - smoothstep(0.03, 0.08, abs(T - 0.64))) * step(nrm.x, 0.25);
        col = lerp(col, float3(0.75, 0.30, 0.09), max(g1, g2) * 0.72);
    } else if (grp == 5) {
        // Crisp vibrant green carrot leaves
        float3 leafBase = float3(0.365, 0.660, 0.290);
        float3 leafHi = float3(0.470, 0.765, 0.365);
        col = lerp(leafBase, leafHi, smoothstep(-0.15, 0.45, nrm.y * 0.5 + nrm.z * 0.6));
    } else {
        // PRTS custom mouth props (oriKind 0=3D Originite Prime, 1=Orundum, 2=120ml Sanity Potion)!
        if (oriKind < 0.5) col = shadeOriginium(oriUV, oriFront, u.headF.x, u.headF.y, u.view.w);
        else if (oriKind < 1.5) col = shadeOrundum(oriUV, oriFront, u.view.w);
        else col = shadeSanity(oriUV, oriFront, u.view.w);
    }

    // ===== BOLD ANIME INTERIOR INK SEAM LINES (2D-LOOK-IN-3D!) =====
    float ow = u.p1.y;
    float iw = ow * 0.56;
    float seam = 0.0;

    // 1. Body vs Coat / Lining / Mouth Item separation
    if (grp == 0) {
        if (dCoat > 0 && dCoat < iw && coatNZ > bodyZ - 4.0) seam = max(seam, cover(dCoat - iw, aa));
        if (dLin > 0 && dLin < iw && linNZ > bodyZ - 2.5) seam = max(seam, cover(dLin - iw, aa));
        if (dCar > 0 && dCar < iw * 0.72 && carNZ + mouthBias > bodyZ - 8.0) seam = max(seam, cover(dCar - iw * 0.72, aa));
        if (dLeaf > 0 && dLeaf < iw * 0.62 && leafNZ + mouthBias > bodyZ - 8.0) seam = max(seam, cover(dLeaf - iw * 0.62, aa));
        if (dOri > 0 && dOri < iw * 0.85 && oriNZ + mouthBias > bodyZ - 10.0) seam = max(seam, cover(dOri - iw * 0.85, aa));
        if (part != 7 && part != 3 && dPaw > 0 && dPaw < iw * 0.68 && pawZ > bodyZ - 3.5)
            seam = max(seam, cover(dPaw - iw * 0.68, aa) * 0.80);
    }
    // 2. Coat interior seams: cyan lining borders, head/ear overlap, hood fold, hanging sleeve overlap, sleeve badge borders
    if (grp == 1) {
        if (dLin > 0 && dLin < iw * 0.88 && linNZ > coatZ - 7.5) seam = max(seam, cover(dLin - iw * 0.88, aa));
        if (dBody > 0 && dBody < iw * 0.92 && bodyNZ > coatZ - 2.0) seam = max(seam, cover(dBody - iw * 0.92, aa));
        if (dBadge > 0 && dBadge < iw * 0.65 && dBadge < 10.0)
            seam = max(seam, cover(dBadge - iw * 0.65, aa));
        if (abs(w.info.w) < 0.2 && dHood > 0 && dHood < iw * 1.0 && hoodZ > coatZ - 6.0)
            seam = max(seam, cover(dHood - iw * 1.0, aa) * 0.96);
        if (abs(w.info.w) < 0.2) {
            if (dSlvL > 0 && dSlvL < iw * 0.85 && slvLZ > coatZ - 2.0) seam = max(seam, cover(dSlvL - iw * 0.85, aa) * 0.90);
            if (dSlvR > 0 && dSlvR < iw * 0.85 && slvRZ > coatZ - 2.0) seam = max(seam, cover(dSlvR - iw * 0.85, aa) * 0.90);
        }
        if (dCar > 0 && dCar < iw * 0.72 && carNZ > coatZ - 6.0) seam = max(seam, cover(dCar - iw * 0.72, aa));
        if (dOri > 0 && dOri < iw * 0.85 && oriNZ > coatZ - 8.0) seam = max(seam, cover(dOri - iw * 0.85, aa));
    }
    // 3. Cyan Lining edges
    if (grp == 2) {
        if (dBody > 0 && dBody < iw * 0.84 && bodyNZ > linZ - 1.5) seam = max(seam, cover(dBody - iw * 0.84, aa));
        if (dCoat > 0 && dCoat < iw * 0.82 && coatNZ > linZ + 1.2) seam = max(seam, cover(dCoat - iw * 0.82, aa));
        float linEdge = cover(abs(dLin) - iw * 0.30, aa);
        if (dCoat < 0 || dBody < 0) seam = max(seam, linEdge * 0.86);
    }
    // 4. Carrot & Leaf crisp thin border separation
    if (grp == 4 && dLeaf > 0 && dLeaf < iw * 0.58 && leafNZ > carZ - 5.0)
        seam = max(seam, cover(dLeaf - iw * 0.58, aa));
    if (grp == 5 && dCar > 0 && dCar < iw * 0.58 && carNZ > leafZ - 4.0)
        seam = max(seam, cover(dCar - iw * 0.58, aa));

    col = lerp(col, ink, clamp(seam, 0.0, 1.0));

    // ===== OUTER SILHOUETTE + SUBTLE LIGHT HALO (SO BLACK OUTLINE STAYS CRISP ON DARK WALLPAPERS) =====
    float inside = cover(D, aa), rim = cover(D - ow, aa);
    float shadow = u.p3.x * (.85 * smoothstep(9.0, -12.0, S) + .75 * smoothstep(8.0, -5.0, contact));
    float outLum = dot(ink, float3(0.3, 0.59, 0.11));
    float4 c;
    if (outLum < 0.35) {
        float hl = 0.28 * smoothstep(ow + 3.8, ow, D);
        c = float4(hl, hl, hl, hl) + float4(0, 0, 0, shadow) * (1.0 - hl);
    } else {
        float halo = .10 * smoothstep(ow + 3.5, ow, D);
        c = float4(0, 0, 0, max(shadow, halo));
    }
    c = c * (1 - rim) + float4(ink, 1) * rim;
    c = c * (1 - inside) + float4(col, 1) * inside;
    return c;
}

float4 shade(float2 at) {
    float s = u.view.x, aa = 1.3 / s;
    float2 p = float2(at.x, u.view.y - at.y) / s;
    int n = int(u.view.z);
    float D = 1e3, best = -1e4, nearest = 1e3, S = 1e3, dh = 1e3, headZ = -1e4, dl = 1e3, legZ = -1e4;
    float dEar = 1e3, dEar2 = 1e3, contact = 1e3; int win = 0, near = 0; float wt = 0, nt = 0; float3 nrm = float3(0, 0, 1);
    [loop] for (int i = 0; i < n; i++) {
        Prim q = pr[i];
        float d = cone(p, q.a.xy, q.b.xy, q.a.w, q.b.w);
        D = smin(D, d, q.up.w);
        float2 ba = q.b.xy - q.a.xy; float t = clamp(dot(p - q.a.xy, ba) / max(dot(ba, ba), 1e-3), 0.0, 1.0);
        float r = lerp(q.a.w, q.b.w, t), z = lerp(q.a.z, q.b.z, t);
        int part = int(q.info.x);
        if (d < nearest) { nearest = d; near = i; nt = t; }
        if (d < 0) {
            float2 off = p - lerp(q.a.xy, q.b.xy, t); float h = sqrt(max(r * r - dot(off, off), 0.0));
            float zz = z + h;
            if (zz > best) { best = zz; win = i; wt = t; nrm = float3(off, h) / r; }
        }
        if (part == 2) { if (d < dh) { dh = d; headZ = z; } }
        if ((part == 4 || part == 6) && d > 0 && d < dl) { dl = d; legZ = z; }
        if (part == 8) { if (q.info.w > 0) dEar = min(dEar, d); else dEar2 = min(dEar2, d); }
        float2 gy = float2(1, 2.1); float ds = cone(p * gy, q.sh.xy * gy, q.sh.zw * gy, q.a.w * .85, q.b.w * .85);
        S = smin(S, ds, 6); if (part == 7) contact = min(contact, ds);
    }
    if (best < -9e3) { win = near; wt = nt; }
    Prim w = pr[win];
    int part = int(w.info.x), pat = int(u.p1.x);
    float T = lerp(w.info.y, w.info.z, wt), dorsal = dot(nrm, w.up.xyz);
    float3 vF = u.headF.xyz, vL = u.headL.xyz, vU = u.headU.xyz;
    float2 hq = (p - u.headC.xy) / u.headC.w; float hh = 1 - dot(hq, hq);
    float3 hv = float3(hq, sqrt(max(hh, 0.0)));
    float f = dot(hv, vF), l = dot(hv, vL), uu = dot(hv, vU);
    bool isHead = part == 2 || part == 12;

    float3 col = u.fur.rgb; float m = 0;
    if (part <= 9 || part == 12) {
        if (pat == 1) {
            float wv = .04 * sin(dorsal * 5);
            if (part == 0 || part == 1) { float b = abs(frac((T + (part == 1 ? .1 : 0.0) + wv) * 3.4) - .5) * 2; m = smoothstep(0.0, .12, b - lerp(1.02, .60, clamp(dorsal * .75 + .55, 0.0, 1.0))); }
            else if (part == 9) { float b = abs(frac(T * 5.5) - .5) * 2; m = smoothstep(.0, .15, b - .5); }
            else if (part >= 3 && part <= 6) { float b = abs(frac(T * 4 + .2) - .5) * 2; m = smoothstep(.0, .15, b - .72) * step(.2, T); }
            else if (part == 2 && hh > 0) {
                float a = max(0.0, 1 - smoothstep(.35, .95, uu));
                [unroll] for (int k = -1; k <= 1; k++) { float len = k == 0 ? .30 : .42; m = max(m, (1 - smoothstep(.03, .065, abs(l - k * .2))) * smoothstep(len, len + .08, uu)); }
                if (abs(l) > .72) m = max(m, 1 - smoothstep(.03, .06, min(abs(uu - .02), abs(uu + .24))));
            }
        } else if (pat == 2) {
            if (part == 0) m = smoothstep(.12, .2, -dorsal - .1);
            if (part == 1) m = smoothstep(.0, .1, -dorsal - .15);
            if (part == 7) m = 1;
            if (part == 4 || part == 6) m = smoothstep(.72, .76, T);
            if (part == 9) m = smoothstep(.74, .76, T);
            if (part == 2 && hh > 0 && f > 0) m = max(smoothstep(.0, .06, .50 - length(float2(l * .95, uu + .52))), smoothstep(0.0, .03, .10 - abs(l) - max(0.0, uu) * .12) * step(uu, .7) * step(-.5, uu) * (u.p3.z == 1 ? 0.0 : 1.0));
            if (part == 12) m = step(dorsal, .25);
        } else if (pat == 3) {
            if (part == 0) m = step(.42, sin(T * 6.5 + 1.2) * .7 + dorsal * .75);
            if (part == 2 && hh > 0) m = step(.0, l * 1.1 + uu * .55 - .28 + .06 * sin(uu * 9));
            if (part == 8) m = w.info.w > 0 ? 1 : 0;
            if (part == 9) m = step(.35, T);
            if (part == 5) m = step(T, .3);
            if (u.p3.z == 4 && part == 8) m = 1;
        } else if (pat == 4) {
            if (part >= 7 && part <= 9) m = 1;
            if (part == 4 || part == 6) m = smoothstep(.45, 1.0, T);
            if (part == 2 && hh > 0) m = 1 - smoothstep(.45, .95, length(float2(l, uu + .22)) + (f < 0 ? 1.0 : 0.0));
            if (part == 12) m = 1;
        } else if (pat == 5) {
            float2 g = part == 2 ? float2(l, uu) * 2.6 + 7 : float2(T * 4 + part * 3.1, dorsal * 2.1 + 9);
            float2 c = floor(g), o = frac(g) - .5; float r = hash(c);
            m = r > .3 ? 1 - smoothstep(.2, .28, length(o - (r - .5) * .3)) : 0;
            if (part == 2 && f > .3 && uu < .25) m = 0;
            if (part == 7) m = 0;
        }
        col = lerp(col, u.fur2.rgb, clamp(m, 0.0, 1.0));
        if (u.p3.z == 1 && part == 7) col = u.inner.rgb;
        if (u.p3.z == 3 && part == 12) col = u.fur2.rgb;
        if (part == 8 && u.p3.z != 4) {
            float d = w.info.w > 0 ? dEar : dEar2, low = u.p3.z == 3 ? 1.0 : smoothstep(.12, .5, T);
            col = lerp(col, u.inner.rgb, cover(d + 2.9, aa * 2) * smoothstep(.15, .4, vF.z) * low);
        }
    } else if (part == 10) col = u.acc.rgb * lerp(.86, 1.0, clamp(nrm.y + .7, 0.0, 1.0));
    else if (part == 11) col = float3(.985, .98, .96) * lerp(.9, 1.0, clamp(nrm.y + .8, 0.0, 1.0));
    if (part == 11 && u.p2.z < 5 && u.p3.w == 1) col = float3(.95, .75, .25) * lerp(.8, 1.05, clamp(nrm.y + .7, 0.0, 1.0));

    col *= lerp(float3(.945, .925, .90), ((float3)(1)), smoothstep(-3.0, -.6, (p.y - u.headC.y) / u.headC.w));

    if (!isHead && part != 8 && part < 10 && headZ > best && dh > 0) col = lerp(col, u.lineC.rgb, cover(abs(dh - .5) - .3, aa) * .85 * smoothstep(.12, .4, vF.z) * smoothstep(-.35, .75, dot(normalize(p - u.headC.xy), normalize(float2(-vF.x, -.45)))));
    if (part < 8 && !isHead && legZ + 2 > best && dl < 2) col = lerp(col, u.lineC.rgb, cover(abs(dl - .4) - .25, aa) * .55);

    if (isHead && hh > 0 && f > 0) {
        float es = .245 * u.p2.w, ex = .43;
        float2 e = float2(abs(l) - ex, uu - .03) / es; float fw = max(aa / u.headC.w / es * 1.1 / max(.3, abs(f)), .02);
        if (abs(l) < 1) {
            int mode = int(u.p1.z); float open = u.p1.w;
            if (mode == 0 && open < .25) mode = 2;
            if (mode == 0) {
                float2 g = float2(e.x, e.y / lerp(.4, 1.0, open)); float r = length(g);
                col = lerp(col, u.eye.rgb, cover(r - 1, fw));
                col = lerp(col, u.pupil.rgb, cover(r - u.p3.y, fw));
                float gl = u.p3.y > .8 ? .24 : .15;
                col = lerp(col, ((float3)(1)), cover(length(g - float2(-.24, .30)) - gl, fw));
            } else if (mode == 3) {
                float r = length(e), a = atan2(e.y, e.x) / 6.28318 * (l > 0 ? 1 : -1);
                float sp = abs(frac(r * 2.1 - a - u.view.w * 1.5) - .5) * 2;
                col = lerp(col, u.eye.rgb, cover(r - 1.05, fw) * smoothstep(.35, .6, sp));
            } else {
                float sg = mode == 1 ? 1 : -1; float2 g = float2(e.x, (e.y * sg + .45));
                float arc = max(abs(length(g) - 1) - .17, -(g.y - .25));
                float3 ec = dot(abs(u.eye.rgb - u.fur.rgb), ((float3)(1))) > .5 && u.p3.y < .8 ? u.eye.rgb : u.pupil.rgb;
                if (dot(abs(ec - u.fur.rgb), ((float3)(1))) < .3) ec = u.eye.rgb;
                col = lerp(col, ec, cover(arc, fw));
            }
        }
        float fa = aa / u.headC.w * 1.2;
        if (u.p2.x > .03) {
            float k = u.p2.x; float2 g = float2(l, uu + .42);
            float mth = max(length(g / float2(.20, .30 * k)) - 1, (g.y - .12 * k) / .2) * .2;
            col = lerp(col, float3(.66, .13, .18), cover(mth, fa));
            col = lerp(col, float3(.95, .50, .52), cover(max(mth, (length((g + float2(0, .22 * k)) / float2(.13, .12)) - 1) * .12), fa));
            float tooth = max(abs(abs(l) - .09) - .035 * clamp((g.y + .02) / (.12 * k) , 0.0, 1.0), -g.y - .02);
            col = lerp(col, ((float3)(1)), cover(max(tooth, mth), fa) * step(.4, k));
        }
        if (u.p2.y >= 0) {
            float2 g = float2(l, uu - .52); float r = length(g), a = atan2(g.x, g.y) / 6.28318;
            float cell = floor(a * 8 + .5), ca = cell / 8 * 6.28318; float2 c = float2(sin(ca), cos(ca)) * .155;
            float on = frac(cell / 8 - u.p2.y);
            float3 sc = dot(u.fur.rgb, ((float3)(.33))) > .5 ? ((float3)(.1)) : ((float3)(1));
            col = lerp(col, sc, cover(length(g - c) - .036, fa) * lerp(.15, 1.0, on * on) * step(r, .3));
        }
    }
    if ((u.p2.z > 0 || u.p3.z == 1 || u.p3.z == 4) && isHead && vF.z > -.25) {
        float reach = u.p3.z == 1 ? 1.34 : (u.p3.z == 4 ? 1.36 : (u.p3.z == 3 ? 1.12 : .97));
        float2 c = u.headC.xy + (vF.xy * reach - vU.xy * (reach > 1.05 ? .24 : .26)) * u.headC.w;
        float2 g = (p - c) / u.headC.w; float3 nc = reach > 1.05 ? float3(.1, .07, .07) : float3(.93, .50, .55);
        float w2 = (reach > 1.05 ? .15 : .085) * max(.55, abs(vF.z)), h2 = reach > 1.05 ? .11 : .06;
        col = lerp(col, nc, cover((length(g / float2(w2, h2)) - 1) * h2, aa / u.headC.w));
    }

    float inside = cover(D, aa), ow = u.p1.y, rim = cover(D - ow, aa);
    float shadow = u.p3.x * (.85 * smoothstep(9.0, -12.0, S) + .75 * smoothstep(8.0, -5.0, contact));
    float halo = .10 * smoothstep(ow + 3.5, ow, D);
    float4 c = float4(0, 0, 0, max(shadow, halo));
    c = c * (1 - rim) + float4(u.outline.rgb, 1) * rim;
    c = c * (1 - inside) + float4(col, 1) * inside;
    return c;
}

static const float2 aaOff[4] = { float2(-.125, -.375), float2(.375, -.125), float2(-.375, .125), float2(.125, .375) };

float4 fs(float4 pos : SV_Position) : SV_Target {
    float4 c = shade(pos.xy); float3 e = fwidth(c.rgb);
    if (max(e.x, max(e.y, e.z)) < .06) return c;
    float4 sum = 0;
    [loop] for (int k = 0; k < 4; k++) sum += shade(pos.xy + aaOff[k]);
    return sum * .25;
}

float4 fsAmiya(float4 pos : SV_Position) : SV_Target {
    float4 c = shadeAmiya(pos.xy); float3 e = fwidth(c.rgb);
    if (max(e.x, max(e.y, e.z)) < .06) return c;
    float4 sum = 0;
    [loop] for (int k = 0; k < 4; k++) sum += shadeAmiya(pos.xy + aaOff[k]);
    return sum * .25;
}
