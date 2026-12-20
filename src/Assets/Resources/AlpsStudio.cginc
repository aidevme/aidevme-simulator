#ifndef ALPS_STUDIO
#define ALPS_STUDIO

// The light of the hangar: what the aircraft and the floor there reflect.

static const float3 LampDir = normalize(float3(0.45, 0.8, -0.4));
static const float3 LampColor = float3(1.12, 1.08, 1.0);
static const float3 HangarDark = float3(0.012, 0.02, 0.04);    // the far end of the hangar
static const float3 HangarHaze = float3(0.028, 0.038, 0.06);     // where the floor meets it

// What you see in a direction: rows of long lamps under the roof, a bright gate behind the camera
// and a dark floor. A higher blur is the view of a rougher surface.
float3 Studio(float3 dir, float blur)
{
    float3 color = lerp(float3(0.03, 0.035, 0.045), float3(0.09, 0.11, 0.15), saturate(dir.y * 0.5 + 0.5));

    // The lamps hang at a height of 1 and run along z.
    float2 roof = dir.xz / max(dir.y, 0.04);
    float soft = 0.06 + blur * 1.5;
    float across = abs(frac(roof.x / 1.7 + 0.5) - 0.5) * 1.7;
    float lamps = 1 - smoothstep(0.2 - soft * 0.5, 0.2 + soft, across);
    lamps *= 1 - smoothstep(2.2, 2.6 + soft * 4, abs(roof.y + 0.4));
    lamps *= 1 - smoothstep(2.6, 3.4 + soft * 2, abs(roof.x));
    lamps *= smoothstep(0, 0.12 + blur, dir.y);
    color += float3(7.5, 7.2, 6.6) * lamps / (1 + blur * 7);

    // Daylight through the gate, low and behind the camera, and a little of it all around.
    float low = exp(-pow(dir.y - 0.1, 2) / (0.012 + blur * 0.3));
    color += float3(1.0, 1.15, 1.4) * low * (0.12 + 0.9 * pow(saturate(-dir.z), 2)) / (1 + blur * 2);

    float3 floorColor = float3(0.055, 0.058, 0.066);
    return lerp(color, floorColor, smoothstep(0.02 + blur * 0.3, -0.1 - blur * 0.3, dir.y));
}

float3 Film(float3 color)
{
    color *= 0.7;
    color = saturate(color * (2.51 * color + 0.03) / (color * (2.43 * color + 0.59) + 0.14));
#ifdef UNITY_COLORSPACE_GAMMA
    color = pow(color, 1 / 2.2);
#endif
    return color;
}

#endif
