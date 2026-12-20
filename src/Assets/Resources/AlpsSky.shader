Shader "Alps/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Pass
        {
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "AlpsCommon.cginc"

            float _PlanetRadius; // metres
            float _Hyper;    // 0 to 1: how far the tunnel of hyperspace has opened
            float4 _HyperForward, _HyperRight, _HyperUp; // where the craft points

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.dir = vertex.xyz;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float3 color = Sky(float3(dir.x, max(dir.y, 0.02), dir.z));

                // On the way to space the sky turns black, and the round Earth sinks below the horizon.
                // The thin air of Mars is left behind sooner.
                float space = smoothstep(12000 - 5000 * _Mars, 70000 - 25000 * _Mars, _Altitude);
                float radius = _PlanetRadius > 0 ? _PlanetRadius : 6371000;
                float cosine = radius / (radius + max(_Altitude, 0));
                float above = dir.y + sqrt(max(1 - cosine * cosine, 0));

                // High cirrus, about 11 km up. Mars has none.
                if (dir.y > 0.02 && space < 1 && _Mars < 0.5)
                {
                    float2 p = dir.xz / dir.y * 1.1 + _Time.y * 0.0015;
                    float streaks = Fbm(float2(p.x * 0.7 + p.y * 0.4, p.y * 2.2) + Fbm(p * 0.8) * 1.6);
                    float cloud = smoothstep(0.50, 0.85, streaks) * smoothstep(0.03, 0.30, dir.y);
                    color = lerp(color, float3(1.15, 1.15, 1.18), cloud * 0.7 * (1 - space));
                }

                if (space > 0)
                {
                    float3 beyond;
                    if (above > 0)
                    {
                        // A thin blue rim of air over the edge of the Earth, and stars.
                        beyond = float3(0.30, 0.55, 1.0) * (exp(-above * 22) * 1.3 + exp(-above * 5) * 0.25);
                        // Over Mars the rim is thinner, and it is dust.
                        if (_Mars > 0.5) beyond = float3(0.95, 0.60, 0.36) * (exp(-above * 45) * 1.1 + exp(-above * 10) * 0.10);
                        float3 grid = dir * 190, cell = floor(grid);
                        float chance = frac(sin(dot(cell, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                        float star = step(0.9965, chance) * smoothstep(0.45, 0.1, length(grid - cell - 0.5));
                        beyond += star * (0.6 + 3 * frac(chance * 91.7)) * smoothstep(0.02, 0.12, above);
                    }
                    else
                    {
                        // The Earth under its haze: the map below dissolves into the same colour. Clouds drift over it.
                        float3 haze = Sky(float3(dir.x, 0.02, dir.z));
                        float2 p = dir.xz / max(-dir.y, 0.05) * 3;
                        float clouds = smoothstep(0.45, 0.8, Fbm(p + Fbm(p * 0.5) * 2));
                        beyond = lerp(haze * float3(0.62, 0.78, 0.98), float3(1.1, 1.1, 1.12), clouds * 0.5);
                        beyond = lerp(beyond, float3(0.45, 0.68, 1.1), exp(above * 14));
                        if (_Mars > 0.5)
                        {
                            // Mars: rust, with darker plains of basalt, no clouds and a pale edge of dust.
                            // It is drawn where the line of sight meets the plane of the map, so it grows as the craft comes down.
                            float2 place = _WorldSpaceCameraPos.xz + _MapOrigin.xz + dir.xz / max(-dir.y, 0.03) * _Altitude;
                            beyond = MarsBelow(place, saturate(-dir.y * 5));
                            beyond = lerp(beyond, float3(1.0, 0.70, 0.46), exp(above * 16));
                        }
                    }
                    color = lerp(color, beyond, space);
                }

                // From Mars the sun is two thirds as wide, and pale.
                float disc = smoothstep(0.99990, 0.99996, lerp(dot(dir, _SunDir.xyz), 1, -1.3 * _Mars));
                color += disc * lerp(float3(20, 20, 20), float3(11, 12, 13), _Mars);

                if (_Hyper > 0)
                {
                    // Streaks of light run outwards from the point ahead; they grow longer as the tunnel opens.
                    float away = acos(clamp(dot(dir, _HyperForward.xyz), -1, 1));
                    float turn = atan2(dot(dir, _HyperUp.xyz), dot(dir, _HyperRight.xyz)) / 6.28318 + 0.5;
                    float lane = floor(turn * 380), chance = frac(sin(lane * 91.345) * 47453.5);
                    float run = frac(away * (0.6 + chance) - _Time.y * (1.5 + 2 * chance) + chance * 7);
                    float streak = smoothstep(lerp(0.03, 0.8, _Hyper), 0, run) * smoothstep(0.5, 0.12, abs(frac(turn * 380) - 0.5));
                    streak *= step(0.45, chance) * smoothstep(0.02, 0.3, away);
                    float3 tunnel = float3(0.008, 0.015, 0.05)
                                  + lerp(float3(0.5, 0.7, 1.0), float3(1, 1, 1), chance) * streak * 3
                                  + float3(0.7, 0.85, 1.0) * exp(-away * away * 20) * 2 * _Hyper
                                  + float3(0.04, 0.10, 0.32) * Fbm(float2(turn * 18, away * 4 - _Time.y * 2.5)) * _Hyper;
                    color = lerp(color, tunnel, saturate(_Hyper * 1.4));
                }
                return Present(color, 1);
            }
            ENDCG
        }
    }
}
