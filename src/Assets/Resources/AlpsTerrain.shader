Shader "Alps/Terrain"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "AlpsCommon.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1)).xyz;
                o.pos = UnityObjectToClipPos(vertex);
                // From far above, the ground is so deep in the picture that the depth buffer cannot tell it
                // from the sky behind it, and the sky would win. The depth stops just in front of the sky.
                if (_Altitude > 5000)
                {
                #if defined(UNITY_REVERSED_Z)
                    o.pos.z = max(o.pos.z, o.pos.w * 3e-6);
                #else
                    o.pos.z = min(o.pos.z, o.pos.w * (1 - 6e-6));
                #endif
                }
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 map = i.world.xz + _MapOrigin.xz;
                float altitude = i.world.y + _MapOrigin.y;
                float3 toEye = _WorldSpaceCameraPos - i.world;
                float dist = length(toEye);
                toEye /= dist;

                float4 surface = UNITY_SAMPLE_TEX2D(_Surface, map / _MapSize.x);
                surface = lerp(surface, SmoothSurface(map / _MapSize.x), saturate(2 - dist / 2000));
                float4 cover = UNITY_SAMPLE_TEX2D(_Cover, map / _MapSize.x);

                float3 n;
                n.xz = surface.xy * 2 - 1;
                n.y = sqrt(saturate(1 - dot(n.xz, n.xz)));

                // Detail fades out before it would alias.
                float nearby = saturate(1 - dist / 9000);
                float closeUp = saturate(1 - dist / 1800);
                float broad = Fbm(map / 420);
                float medium = nearby > 0 ? lerp(0.5, Fbm(map / 45), nearby) : 0.5;
                float fine = lerp(0.5, Noise(map / 3.5), closeUp);
                float detail = medium * 0.7 + fine * 0.3;

                float bump = 0.9 * nearby;
                float2 slopeNoise = nearby > 0 ? float2(Fbm(map / 60 + 7.7), Fbm(map / 60 + 91.3)) - 0.5 : 0;
                float3 rough = normalize(n + float3(slopeNoise.x, 0, slopeNoise.y) * bump * (0.25 + 1 - n.y));
                float steep = 1 - n.y;

                float3 meadow = lerp(float3(0.10, 0.19, 0.035), float3(0.17, 0.22, 0.055), broad);
                float3 alpine = lerp(float3(0.19, 0.19, 0.075), float3(0.25, 0.21, 0.11), broad);
                float3 color = lerp(meadow, alpine, smoothstep(1300, 2400, altitude + broad * 300));
                color *= 0.7 + 0.6 * detail;

                float strata = 0.5 + 0.5 * sin(altitude * 0.07 + broad * 14 + medium * 5);
                float3 rock = lerp(float3(0.10, 0.093, 0.088), float3(0.29, 0.27, 0.245), detail * 0.82 + strata * 0.18 * nearby);
                float rocky = max(smoothstep(0.25, 0.75, surface.a + (detail - 0.5) * 0.5),
                                  smoothstep(0.30, 0.46, steep + (detail - 0.5) * 0.16));
                color = lerp(color, rock, rocky);

                float forest = smoothstep(0.25, 0.7, cover.r + (detail - 0.5) * 0.4) * (1 - smoothstep(0.45, 0.65, steep));
                color = lerp(color, float3(0.022, 0.052, 0.02) * (0.5 + detail), forest);

                float plot = Hash(floor(map / 24));
                float3 town = lerp(color, float3(0.30, 0.28, 0.26), 0.35 + 0.4 * plot);
                // Roofs beyond the distance where houses are drawn (see SceneryView.cs)
                float roofs = smoothstep(2500, 3200, dist) * (plot > 0.45 ? 0.75 : 0.1);
                town = lerp(town, lerp(float3(0.27, 0.10, 0.06), float3(0.20, 0.14, 0.11), frac(plot * 37)), roofs);
                color = lerp(color, town, smoothstep(0.15, 0.8, cover.a));

                float snow = max(smoothstep(0.3, 0.7, cover.g + (detail - 0.5) * 0.4),
                                 smoothstep(2900, 3500, altitude + (broad - 0.5) * 700));
                snow *= 1 - smoothstep(0.34, 0.52, steep + (detail - 0.5) * 0.22);
                color = lerp(color, float3(0.80, 0.85, 0.92) * (0.93 + 0.1 * detail), snow);

                if (_Mars > 0.5)
                {
                    // Mars has no land cover. The fourth channel of the surface map is how bright the ground is
                    // in the image from orbit: dark basalt sand, rust-coloured regolith, pale dust.
                    float tone = surface.a + (detail - 0.5) * 0.22 + (broad - 0.5) * 0.08;
                    float3 basalt = float3(0.085, 0.050, 0.036), regolith = float3(0.33, 0.150, 0.070), dust = float3(0.60, 0.33, 0.17);
                    color = lerp(basalt, regolith, smoothstep(0.05, 0.45, tone));
                    color = lerp(color, dust, smoothstep(0.45, 0.95, tone));
                    // Bare rock shows where it is too steep for dust to lie.
                    color = lerp(color, basalt * 1.7, 0.6 * smoothstep(0.30, 0.55, steep + (detail - 0.5) * 0.2));
                    color *= 0.82 + 0.36 * detail;
                    // Close up: ripples in the sand and stones, too small for the data.
                    float2 grain = float2(Noise(map / 2.5 + 13.1), Noise(map / 2.5 + 57.9)) - 0.5;
                    rough = normalize(rough + float3(grain.x, 0, grain.y) * 0.45 * closeUp);
                    float atHand = saturate(1 - dist / 90);
                    color *= lerp(1, 0.82 + 0.36 * Noise(map / 0.09 + 5.3), atHand);
                    color = lerp(color, basalt * 2, 0.6 * atHand * smoothstep(0.80, 0.88, Noise(map / 0.22 + 31.7)));
                    snow = 0;
                }

                float3 normal = normalize(lerp(rough, n, snow * 0.7));
                float sunLight = saturate(dot(normal, _SunDir.xyz)) * surface.b;
                float3 light = SunColor * sunLight + SkyFill * (0.55 + 0.45 * normal.y)
                             + float3(0.16, 0.14, 0.10) * (1 - normal.y);
                color *= light;

                float water = smoothstep(0.35, 0.65, cover.b);
                if (water > 0)
                {
                    float2 ripple = float2(Noise(map / 9 + _Time.y * 0.5), Noise(map / 9 - _Time.y * 0.45 + 40)) - 0.5;
                    float3 wave = normalize(float3(ripple.x * 0.06 * nearby, 1, ripple.y * 0.06 * nearby));
                    float fresnel = 0.03 + 0.97 * pow(1 - saturate(dot(wave, toEye)), 5);
                    float3 mirrored = reflect(-toEye, wave);
                    mirrored.y = abs(mirrored.y);
                    float glint = pow(saturate(dot(mirrored, _SunDir.xyz)), 350) * 9 * surface.b;
                    float3 lake = lerp(float3(0.015, 0.13, 0.17) * (0.6 + surface.b), Sky(mirrored) * 0.8, fresnel);
                    color = lerp(color, lake + glint * SunColor * 0.3, water);
                }

                return Present(Haze(color, i.world), 1);
            }
            ENDCG
        }
    }
}
