// Field3D style-B ending: the world behind the runner breaks apart like glass.
// A world-space Voronoi pattern (jittered grid, cell size G) on the ground plane, in the "shatter frame"
// (x, z + zOffset: the runner's 1000 m wraps don't move it). A front sweeps along +z; s(p) = metres behind it.
// Ahead of the front (crack zone) pale cracks spread along the cell borders; behind it every cell breaks off
// after its own random delay, drops, tilts and turns about its seed, dither-fades and is gone (void below).
// Everything that stands on a cell (wheat clumps, poles, debris…) uses the cell under its instance origin, so it
// falls with that cell. Globals are set by StyleBWorld; _SB_Shatter.x = 0 turns all of it off (no change at all).
#ifndef EMET_STYLEB_SHATTER_INCLUDED
#define EMET_STYLEB_SHATTER_INCLUDED

float4 _SB_Shatter;      // x on, y front position (shatter frame z), z local z -> shatter frame z, w cell size G (m)
float4 _SB_ShatterB;     // x crack zone ahead of the front (m), y fall length (m), z break jitter (m), w front lag per m of |x|
float4 _SB_ShatterC;     // x fall depth (m), y max tilt (deg), z front wobble (m)
float4 _SB_CrackPale;    // linear
float4 _SB_CrackBright;  // linear

uint SB_HashU(int2 c, uint k)
{
    uint h = (uint)c.x * 0x8da6b343u ^ (uint)c.y * 0xd8163841u ^ k * 0xcb1ab31fu;
    h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12; h *= 0x297a2d39u; h ^= h >> 15;
    return h;
}
float SB_Rand(int2 c, uint k) { return (SB_HashU(c, k) & 0xffffff) / 16777216.0; }
float2 SB_Seed(int2 c, float g) { return (float2(c) + 0.15 + 0.7 * float2(SB_Rand(c, 1u), SB_Rand(c, 2u))) * g; }

bool SB_ShatterOn() { return _SB_Shatter.x > 0.5; }
float2 SB_Frame(float3 ws) { return float2(ws.x, ws.z + _SB_Shatter.z); }

/// Nearest seed of p (3x3 search; seeds are jittered inside their own grid cell).
int2 SB_Nearest(float2 p, float g, out float2 seed)
{
    int2 b = (int2)floor(p / g);
    float best = 1e9; int2 bi = b; seed = 0;
    for (int j = -1; j <= 1; j++)
        for (int i = -1; i <= 1; i++)
        {
            int2 c = b + int2(i, j);
            float2 s = SB_Seed(c, g);
            float2 d = s - p;
            float dd = dot(d, d);
            if (dd < best) { best = dd; bi = c; seed = s; }
        }
    return bi;
}

/// Distance from p (inside cell id with seed s) to that cell's border.
float SB_Border(float2 p, int2 id, float2 s, float g)
{
    float bd = 1e9;
    for (int j = -2; j <= 2; j++)
        for (int i = -2; i <= 2; i++)
        {
            if (i == 0 && j == 0) continue;
            int2 c = id + int2(i, j);
            float2 o = SB_Seed(c, g);
            float2 n = o - s;
            float len = length(n);
            bd = min(bd, dot(0.5 * (o + s) - p, n / max(len, 1e-4)));
        }
    return bd;
}

/// Metres behind the front at p (positive = consumed side). The sides lag; the line wobbles.
float SB_Behind(float2 p)
{
    float wob = _SB_ShatterC.z * (sin(p.x * 0.045 + 1.7) * 0.6 + sin(p.x * 0.013 - 0.4) * 0.4);
    return _SB_Shatter.y - p.y - _SB_ShatterB.w * abs(p.x) + wob;
}

/// Fall progress of a cell: < 0 intact, 0..1 falling, >= 1 gone.
float SB_Fall(int2 id, float2 seed)
{
    return (SB_Behind(seed) - SB_Rand(id, 3u) * _SB_ShatterB.z) / max(_SB_ShatterB.y, 0.01);
}

/// Moves a world position with its falling cell (pivot = the cell's seed on the ground).
float3 SB_FallMove(float3 ws, int2 id, float2 seed, float f)
{
    if (f <= 0) return ws;
    float3 pivot = float3(seed.x, 0, seed.y - _SB_Shatter.z);
    float a = SB_Rand(id, 5u) * 6.2831853;
    float3 axis = float3(cos(a), 0, sin(a));
    float ang = radians(_SB_ShatterC.y) * f * (2 - f) * (0.35 + 0.65 * SB_Rand(id, 6u));   // tilts early, drops later
    float yaw = (SB_Rand(id, 7u) - 0.5) * 0.9 * f;
    float3 v = ws - pivot;
    float cy = cos(yaw), sy = sin(yaw);
    v = float3(cy * v.x + sy * v.z, v.y, -sy * v.x + cy * v.z);
    float c = cos(ang), s = sin(ang);
    v = v * c + cross(axis, v) * s + axis * dot(axis, v) * (1 - c);
    float drop = _SB_ShatterC.x * f * f + 0.8 * f;
    return pivot + v - float3(0, drop, 0);
}

/// 4x4 Bayer threshold (0..1) on the 480x270 output grid.
static const float SB_BayerM[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
float SB_Bayer(float2 pixel)
{
    uint2 q = (uint2)pixel & 3u;
    return (SB_BayerM[q.y * 4 + q.x] + 0.5) / 16.0;
}

/// Dither-fade a falling cell: solid until f = 0.55, gone at f = 1.
void SB_ClipFall(float f, float2 pixel)
{
    if (f >= 1) discard;
    float fade = saturate((f - 0.55) / 0.45);
    if (fade > 0 && SB_Bayer(pixel) < fade) discard;
}

/// Crack line strength (0..1) on the intact ground at p, 1-2 output pixels wide.
float SB_Cracks(float2 p, int2 id, float2 seed, float g)
{
    float c = (SB_Behind(p) + _SB_ShatterB.x) / max(_SB_ShatterB.x, 0.01);   // 0 at the crack zone's edge, 1 at the front
    if (c <= 0) return 0;
    float px = max(fwidth(p.x) + fwidth(p.y), 1e-5);
    float density = saturate(g / px / 8.0);                                // fade out where cells shrink to a few pixels
    // cell borders: each cell shows its border once the crack wave reaches its own random threshold
    float r = SB_Rand(id, 4u);
    float on = saturate((c - r * 0.85) * 5.0);
    float bd = SB_Border(p, id, seed, g);
    float edge1 = 1 - saturate(bd / (px * 0.6));
    // finer splinters inside the cell, later
    float g2 = g * 0.42;
    float2 s2;
    int2 id2 = SB_Nearest(p, g2, s2);
    float on2 = saturate((c - 0.45 - SB_Rand(id2, 4u) * 0.5) * 4.0);
    float edge2 = 0;
    if (on2 > 0) edge2 = (1 - saturate(SB_Border(p, id2, s2, g2) / (px * 0.45))) * on2 * saturate(g2 / px / 6.0);
    return saturate(max(edge1 * on, edge2 * 0.8)) * density;
}

float3 SB_CrackColor(float k) { return lerp(_SB_CrackPale.rgb, _SB_CrackBright.rgb, saturate(k)) * 1.25; }

#endif
