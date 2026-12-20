#ifndef ALPS_COMMON
#define ALPS_COMMON

#ifndef UNITY_SAMPLE_TEX2D_LOD
#define UNITY_SAMPLE_TEX2D_LOD(tex, uv, lod) tex.SampleLevel(sampler##tex, uv, lod)
#endif

// Set from Game.cs
float4 _MapOrigin;   // map position of the world origin, in metres; y leads to the height above the lowest level of the map
float _Mars;         // 1 over Mars: dust in the air and rust on the ground
float _Altitude;     // of the camera above the lowest level of the map, in metres
float4 _MapSize;     // x = edge length of the map in metres, y = in texture pixels
float4 _SunDir;      // direction towards the sun
UNITY_DECLARE_TEX2D(_Surface);  // normal.x, normal.z, sun visibility, bare rock
UNITY_DECLARE_TEX2D(_Cover);    // forest, snow/ice, water, built-up

// On Mars the sun is further away and the light from the sky is the colour of its dust.
#define SunColor lerp(float3(3.3, 2.95, 2.45), float3(2.75, 2.35, 1.9), _Mars)
#define SkyFill lerp(float3(0.42, 0.56, 0.82), float3(0.60, 0.46, 0.33), _Mars)

float Hash(float2 p)
{
    float3 q = frac(p.xyx * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float Noise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}

float Fbm(float2 p)
{
    float sum = 0, weight = 0.5;
    for (int i = 0; i < 4; i++)
    {
        sum += Noise(p) * weight;
        p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6) + 17.3;
        weight *= 0.5;
    }
    return sum / 0.9375;
}

// The surface map with B-spline filtering, so that its coarse cells do not show up close.
float4 SmoothSurface(float2 uv)
{
    float size = _MapSize.y;
    float2 p = uv * size - 0.5;
    float2 cell = floor(p), f = p - cell, g = 1 - f;
    float2 w0 = g * g * g / 6, w1 = 2.0 / 3 - 0.5 * f * f * (2 - f);
    float2 w3 = f * f * f / 6, w2 = 1 - w0 - w1 - w3;
    float2 s0 = w0 + w1, s1 = w2 + w3;
    float2 a = (cell - 0.5 + w1 / s0) / size, b = (cell + 1.5 + w3 / s1) / size;
    return (UNITY_SAMPLE_TEX2D_LOD(_Surface, float2(a.x, a.y), 0) * s0.x
          + UNITY_SAMPLE_TEX2D_LOD(_Surface, float2(b.x, a.y), 0) * s1.x) * s0.y
         + (UNITY_SAMPLE_TEX2D_LOD(_Surface, float2(a.x, b.y), 0) * s0.x
          + UNITY_SAMPLE_TEX2D_LOD(_Surface, float2(b.x, b.y), 0) * s1.x) * s1.y;
}

float3 Sky(float3 dir)
{
    float up = saturate(dir.y);
    float sun = saturate(dot(dir, _SunDir.xyz));
    if (_Mars > 0.5)
    {
        // Butterscotch from the dust, lighter towards the horizon. Around the sun the dust scatters blue.
        float3 dusty = lerp(float3(0.80, 0.60, 0.40), float3(0.40, 0.27, 0.17), 1 - exp(-up * 3.5));
        return dusty + float3(0.45, 0.62, 0.95) * (pow(sun, 12) * 0.22 + pow(sun, 120) * 0.6);
    }
    float3 sky = lerp(float3(0.60, 0.74, 0.92), float3(0.10, 0.24, 0.58), 1 - exp(-up * 4.5));
    return sky + float3(1.0, 0.8, 0.55) * (pow(sun, 8) * 0.14 + pow(sun, 90) * 0.35);
}

// Mars seen from far above, at a place on the plane of the map in metres: rust, with darker plains of basalt.
// The map dissolves into this at its edge, and the sky draws it below the horizon.
float3 MarsBelow(float2 place, float fine)
{
    float2 p = place / 120000;
    float plains = smoothstep(0.35, 0.70, Fbm(p + Fbm(p * 0.5 + 3.1) * 1.5));
    float3 ground = lerp(float3(0.70, 0.33, 0.145), float3(0.40, 0.19, 0.095), plains);
    // Finer and finer mottling, where it is near enough to be told apart.
    float mottled = 0.5 * Fbm(p * 7 + 11.3) + 0.3 * Fbm(p * 31 + 5.7) + 0.2 * Fbm(p * 130 + 23.1);
    return ground * lerp(1, 0.62 + 0.76 * mottled, fine);
}

// Blue haze that thins out with altitude; on Mars it is dust, which reaches higher and takes the blue away.
// Scenery near the map edge dissolves completely.
float3 Haze(float3 color, float3 worldPos)
{
    float3 ray = worldPos - _WorldSpaceCameraPos;
    float dist = length(ray);
    float meanHeight = 0.5 * (worldPos.y + _WorldSpaceCameraPos.y) + _MapOrigin.y;
    float density = 2.4e-5 * exp(-max(meanHeight, 0) / 3500);
    float3 keep = exp(-dist * density * float3(0.75, 1.0, 1.45));
    if (_Mars > 0.5) keep = exp(-dist * 1.6e-5 * exp(-max(meanHeight, 0) / 11000) * float3(0.85, 1.0, 1.3));

    float2 uv = (worldPos.xz + _MapOrigin.xz) / _MapSize.x;
    float2 edge = min(uv, 1 - uv) * _MapSize.x;
    float inside = smoothstep(200, 5000 + 4000 * _Mars, min(edge.x, edge.y));
    if (_Mars < 0.5) keep *= inside;

    float3 dir = ray / max(dist, 0.001);
    float3 air = Sky(normalize(float3(dir.x, max(dir.y, 0.02), dir.z)));
    // From space the edge of the map of Mars meets the planet around it, not the sky.
    if (_Mars > 0.5 && inside < 1)
        color = lerp(lerp(air, MarsBelow(uv * _MapSize.x, 1), smoothstep(7000, 45000, _Altitude)), color, inside);
    return lerp(air, color, keep);
}

float4 Present(float3 color, float alpha)
{
    color *= 0.62;
    color = saturate(color * (2.51 * color + 0.03) / (color * (2.43 * color + 0.59) + 0.14));
#ifdef UNITY_COLORSPACE_GAMMA
    color = pow(color, 1 / 2.2);
#endif
    return float4(color, alpha);
}

#endif
