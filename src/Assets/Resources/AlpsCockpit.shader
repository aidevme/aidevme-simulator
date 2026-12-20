// Cockpit surfaces with physically based shading. The alpha value of the vertex colour picks the material.
Shader "Alps/Cockpit"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-10" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "AlpsCommon.cginc"

            // Keep in step with CockpitGeometry.cs
            #define MAT_POWDER 0
            #define MAT_LEATHER 1
            #define MAT_GLOSS 2
            #define MAT_METAL 3
            #define MAT_PLASTIC 4
            #define MAT_PRINTED 5
            #define MAT_HORIZON 6
            #define MAT_MAP 7
            #define MAT_LIT 8
            #define MAT_MATTE 9
            #define MAT_FABRIC 10
            #define MAT_PFD 11
            #define MAT_EICAS 12
            #define MAT_MCP 13
            #define MAT_GLOW 14

            UNITY_DECLARE_TEX2D(_CockpitAtlas);
            UNITY_DECLARE_TEX2D(_CockpitShadow);
            float4x4 _WorldToCockpit;
            float4 _ShadowRight, _ShadowUp, _ShadowToSun; // see AlpsCockpitShadow.shader
            float4 _Attitude;  // sin and cos of the bank angle, pitch in degrees
            float4 _MapCentre; // map position x and z, sin and cos of the heading
            float4 _FlightData; // speed in km/h, altitude in m, heading in degrees, climb in m/s
            float4 _EngineData; // engine power 0..1, 1 for holographic displays
            float4 _CockpitShield; // middle of the cabin (x), top of the glare shield, its curvature, how open the cabin is to the sky

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 color : TEXCOORD2;
                float3 local : TEXCOORD3;
                float2 uv : TEXCOORD4;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
                o.local = mul(_WorldToCockpit, float4(o.world, 1)).xyz;
                o.color = float4(v.color.rgb * v.color.rgb, v.color.a * 255);
                o.uv = v.uv;
                return o;
            }

            float SunVisibility(float3 local)
            {
                float3 p = float3(dot(local, _ShadowRight.xyz) + _ShadowRight.w, dot(local, _ShadowUp.xyz) + _ShadowUp.w,
                                  dot(local, _ShadowToSun.xyz) + _ShadowToSun.w);
                if (max(abs(p.x), abs(p.y)) > 0.98) return 1;
                float2 uv = float2(p.x, -p.y) * 0.5 + 0.5;
                float lit = 0;
                for (int y = -2; y <= 2; y++)
                    for (int x = -2; x <= 2; x++)
                        lit += UNITY_SAMPLE_TEX2D_LOD(_CockpitShadow, uv + float2(x, y) * 0.0011, 0).r < p.z + 0.0035 ? 1 : 0;
                return lit / 25;
            }

            float3 Wobble(float3 p)
            {
                return float3(Noise(p.yz + p.x * 1.3), Noise(p.zx + p.y * 1.7 + 31), Noise(p.xy + p.z * 1.1 + 67)) - 0.5;
            }

            float Line(float distance, float halfWidth, float blur)
            {
                return 1 - smoothstep(halfWidth - blur, halfWidth + blur, abs(distance));
            }

            float3 ArtificialHorizon(float2 uv)
            {
                float blur = 0.5 * (fwidth(uv.x) + fwidth(uv.y)) + 0.002;
                float2 q = float2(uv.x * _Attitude.y - uv.y * _Attitude.x, uv.x * _Attitude.x + uv.y * _Attitude.y);
                float degreesUp = q.y / 0.018 + _Attitude.z;
                float3 color = lerp(float3(0.085, 0.048, 0.022), float3(0.045, 0.20, 0.46), smoothstep(-1, 1, degreesUp / (blur / 0.018)));
                float ladder = Line(q.y + _Attitude.z * 0.018, 0.008, blur);
                for (int i = -3; i <= 3; i++)
                    if (i != 0) ladder = max(ladder, Line(q.y + (_Attitude.z - i * 10) * 0.018, 0.006, blur) * step(abs(q.x), abs(i) == 2 ? 0.26 : 0.15));
                color = lerp(color, 0.8, ladder * step(length(uv), 0.80));

                // Bank scale: turns with the horizon, outside the ball
                float radius = length(uv);
                color = lerp(color, float3(0.012, 0.012, 0.014), smoothstep(0.80 - blur, 0.80 + blur, radius));
                float angle = atan2(q.x, q.y) * 57.2958, nearest = round(angle / 15) * 15;
                float mark = Line((angle - nearest) / 57.2958 * radius, nearest == 0 ? 0.02 : 0.009, blur) * step(0.82, radius) * step(radius, 0.95) * step(abs(angle), 62);
                color = lerp(color, 0.75, mark);

                // Fixed aircraft symbol
                float wings = Line(uv.y, 0.018, blur) * step(0.16, abs(uv.x)) * step(abs(uv.x), 0.52);
                wings = max(wings, 1 - smoothstep(0.035 - blur, 0.035 + blur, radius));
                wings = max(wings, step(abs(uv.x), (uv.y - 0.70) * 0.6) * step(uv.y, 0.79));
                return lerp(color, float3(0.95, 0.35, 0.04), wings);
            }

            float ToSegment(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a, ba = b - a;
                return length(pa - ba * saturate(dot(pa, ba) / dot(ba, ba)));
            }

            // A seven-segment digit in the unit square.
            float Digit(float2 p, int n, float blur)
            {
                static const int masks[10] = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };
                int mask = masks[n];
                float2 tl = float2(.24, .88), tr = float2(.76, .88), ml = float2(.24, .5), mr = float2(.76, .5), bl = float2(.24, .12), br = float2(.76, .12);
                float d = 1;
                if (mask & 1) d = min(d, ToSegment(p, tl, tr));
                if (mask & 2) d = min(d, ToSegment(p, tr, mr));
                if (mask & 4) d = min(d, ToSegment(p, mr, br));
                if (mask & 8) d = min(d, ToSegment(p, bl, br));
                if (mask & 16) d = min(d, ToSegment(p, ml, bl));
                if (mask & 32) d = min(d, ToSegment(p, tl, ml));
                if (mask & 64) d = min(d, ToSegment(p, ml, mr));
                return 1 - smoothstep(0.065 - blur, 0.065 + blur, d);
            }

            // A whole number without leading zeros; p.x counts the digits, p.y runs from 0 to 1.
            float Number(float2 p, float value, int digits, float blur)
            {
                if (p.x < 0 || p.x >= digits || p.y < 0 || p.y > 1) return 0;
                int place = digits - 1 - (int)floor(p.x);
                float v = floor(abs(value) + 0.5), divisor = pow(10.0, place);
                if (place > 0 && v < divisor - 0.5) return 0;
                int n = (int)fmod(floor(v / divisor + 0.001), 10.0);
                return Digit(float2(frac(p.x), p.y), clamp(n, 0, 9), blur);
            }

            // A moving scale with a read-out in the middle, as on a primary flight display.
            float3 Tape(float3 color, float2 p, float value, float scale, float minor, float labelStep, int digits, float blur)
            {
                float halfWidth = 0.066 * digits;
                if (abs(p.x) > halfWidth || abs(p.y) > 0.80) return color;
                color = lerp(color, float3(0.02, 0.025, 0.03), 0.72);
                float v = value + p.y * scale;
                float toTick = abs(frac(v / minor + 0.5) - 0.5) * minor / scale;
                color = lerp(color, 0.9, Line(toTick, 0.005, blur) * step(halfWidth - 0.06, p.x) * step(0, v));
                float label = round(v / labelStep) * labelStep, y = (label - value) / scale;
                float2 at = float2((p.x + halfWidth - 0.015) / 0.062, (p.y - y) / 0.10 + 0.5);
                if (label >= 0) color = lerp(color, 0.85, Number(at, label, digits, blur / 0.10));
                if (abs(p.y) < 0.105)
                {
                    color = lerp(float3(0, 0, 0), 0.9, Line(abs(p.y) - 0.10, 0.005, blur));
                    at = float2((p.x + digits * 0.047) / 0.094, p.y / 0.16 + 0.5);
                    color = lerp(color, float3(0.95, 1, 0.95), Number(at, value, digits, blur / 0.16));
                }
                return color;
            }

            // Primary flight display: the horizon across the whole screen, speed on the left, altitude on the right, heading on top.
            float3 Pfd(float2 uv)
            {
                float blur = 0.75 * (fwidth(uv.x) + fwidth(uv.y)) + 0.002;
                const float degree = 0.028;
                float2 q = float2(uv.x * _Attitude.y - uv.y * _Attitude.x, uv.x * _Attitude.x + uv.y * _Attitude.y);
                float degreesUp = q.y / degree + _Attitude.z;
                float3 color = lerp(float3(0.30, 0.17, 0.06), float3(0.06, 0.30, 0.70), smoothstep(-1, 1, degreesUp / (blur / degree)));
                color *= 0.8 + 0.2 * smoothstep(0, 25, abs(degreesUp));
                float ladder = 0;
                for (int k = -9; k <= 9; k++)
                {
                    if (k == 0) continue;
                    bool ten = (k % 2) == 0;
                    ladder = max(ladder, Line(q.y + (_Attitude.z - k * 5) * degree, ten ? 0.005 : 0.004, blur) * step(abs(q.x), ten ? 0.24 : 0.11));
                }
                ladder *= step(abs(uv.x), 0.62) * step(abs(uv.y), 0.70);
                color = lerp(color, 1, max(ladder, Line(q.y + _Attitude.z * degree, 0.005, blur)));

                float symbol = Line(uv.y, 0.016, blur) * step(0.15, abs(uv.x)) * step(abs(uv.x), 0.44);
                symbol = max(symbol, 1 - smoothstep(0.028 - blur, 0.028 + blur, length(uv)));
                color = lerp(color, float3(1, 0.85, 0.1), symbol);

                color = Tape(color, float2(uv.x + 0.98, uv.y), _FlightData.x, 200, 20, 100, 4, blur);
                color = Tape(color, float2(uv.x - 0.92, uv.y), _FlightData.y, 1000, 100, 500, 5, blur);

                // Heading: a strip of marks every ten degrees and the number above it
                if (uv.y > 0.80 && abs(uv.x) < 0.56)
                {
                    color = lerp(color, float3(0.02, 0.025, 0.03), 0.8);
                    float h = _FlightData.z + uv.x * 60, toMark = abs(frac(h / 10 + 0.5) - 0.5) * 10 / 60;
                    color = lerp(color, 0.9, Line(toMark, 0.005, blur) * step(uv.y, 0.86));
                    float2 at = float2((uv.x + 0.105) / 0.07, (uv.y - 0.875) / 0.11);
                    color = lerp(color, float3(1, 0.5, 1), Number(at, fmod(_FlightData.z + 360, 360), 3, blur / 0.11));
                    color = lerp(color, float3(1, 0.5, 1), Line(uv.x, 0.006, blur) * step(uv.y, 0.87));
                }
                return color;
            }

            // Engine display: a round gauge with its number for every engine (across) and every quantity (down).
            float3 Eicas(float2 uv)
            {
                float blur = fwidth(uv.x) + fwidth(uv.y) + 0.004;
                float2 cell = floor(uv), c = frac(uv) - 0.5;
                float value = saturate((0.21 + 0.74 * _EngineData.x) * (0.97 + 0.05 * Hash(cell * 7.3 + 1.7)) * (0.82 + 0.18 * frac(cell.y * 0.37 + 0.3)));
                float r = length(c), angle = atan2(c.x, c.y) * 57.2958, needle = -135 + 225 * value;
                float3 color = float3(0.012, 0.014, 0.018);
                float swept = step(-135, angle) * step(angle, 90);
                color = lerp(color, float3(0.16, 0.17, 0.18), step(r, 0.34) * swept * step(angle, needle));
                color = lerp(color, 0.85, Line(r - 0.36, 0.010, blur) * swept);
                color = lerp(color, float3(0.95, 0.12, 0.08), Line(r - 0.36, 0.03, blur) * step(76, angle) * step(angle, 90));
                float2 tip = float2(sin(radians(needle)), cos(radians(needle))) * 0.35;
                color = lerp(color, float3(0.35, 1, 0.45), Line(ToSegment(c, 0, tip), 0.012, blur));
                float2 at = float2((c.x - 0.04) / 0.13, (c.y + 0.44) / 0.24);
                color = lerp(color, float3(0.35, 1, 0.45), Number(at, value * 100, 3, blur / 0.2));
                return color;
            }

            // The windows of the autopilot panel: speed, heading and altitude.
            float3 Mcp(float2 uv)
            {
                float blur = fwidth(uv.y) + 0.01;
                static const float3 windows[3] = { float3(0.14, 250, 3), float3(0.42, 45, 3), float3(0.74, 10000, 5) };
                float lit = 0, frame = 0;
                for (int k = 0; k < 3; k++)
                {
                    float width = windows[k].z * 0.034;
                    float2 at = float2((uv.x - windows[k].x + width / 2) / 0.034, (uv.y - 0.2) / 0.6);
                    lit = max(lit, Number(at, windows[k].y, (int)windows[k].z, blur));
                    frame = max(frame, step(abs(uv.x - windows[k].x), width / 2 + 0.012) * step(abs(uv.y - 0.5), 0.42));
                }
                return float3(1, 0.62, 0.12) * lit + float3(0.03, 0.02, 0.012) * frame;
            }

            float3 Styled(float3 color)
            {
                // The holographic displays of a spacecraft: one colour, scan lines.
                if (_EngineData.y < 0.5) return color;
                float brightness = dot(color, float3(0.35, 0.5, 0.15));
                return (brightness * brightness * 1.5 + 0.015) * float3(0.25, 0.95, 1.0);
            }

            float3 MovingMap(float2 uv)
            {
                float2 p = (uv - float2(0.5, 0.38)) * float2(1.44, 1);
                float2 turned = float2(p.x * _MapCentre.w + p.y * _MapCentre.z, p.y * _MapCentre.w - p.x * _MapCentre.z);
                float2 at = (_MapCentre.xy + turned * 16000) / _MapSize.x;
                float4 cover = UNITY_SAMPLE_TEX2D(_Cover, at), surface = UNITY_SAMPLE_TEX2D(_Surface, at);
                float3 color = float3(0.30, 0.38, 0.20);
                color = lerp(color, float3(0.36, 0.33, 0.29), surface.a);
                color = lerp(color, float3(0.10, 0.22, 0.09), cover.r);
                color = lerp(color, float3(0.62, 0.30, 0.12), cover.a);
                color = lerp(color, float3(0.80, 0.86, 0.92), cover.g);
                color *= saturate(0.55 + 1.3 * ((surface.y - 0.5) - (surface.x - 0.5)) + 0.35);
                color = lerp(color, float3(0.03, 0.18, 0.46), smoothstep(0.3, 0.6, cover.b));

                float radius = length(p), blur = fwidth(p.x) + 0.0005;
                color = lerp(color, 0.85, max(Line(radius - 0.3125, 0.0018, blur), Line(radius - 0.15625, 0.0012, blur)) * 0.6); // 5 and 2.5 km
                color = lerp(color, float3(0.9, 0.1, 0.8), Line(p.x, 0.0025, blur) * step(0.03, p.y)); // track
                float2 a = float2(abs(p.x), p.y);
                float plane = max(step(a.x, 0.006) * step(abs(a.y), 0.035), max(step(a.x, 0.034) * step(abs(a.y - 0.004 + a.x * 0.25), 0.006),
                                  step(a.x, 0.014) * step(abs(a.y + 0.029), 0.004)));
                color = lerp(color, float3(1, 1, 1), plane);
                return color;
            }

            float3 Surroundings(float3 dir, float roughness)
            {
                float3 ground = float3(0.13, 0.15, 0.11);
                float spread = 0.06 + roughness * 0.7;
                return lerp(ground, Sky(normalize(float3(dir.x, max(dir.y, 0.03), dir.z))), smoothstep(-spread, spread, dir.y));
            }

            float4 frag(v2f i) : SV_Target
            {
                // 32 is added to the material of parts outside the cabin.
                int material = (int)(i.color.a + 0.5);
                bool outside = material >= 32;
                if (outside) material -= 32;
                float3 p = i.local, base = i.color.rgb, glow = 0;
                float3 toEye = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal);
                if (dot(n, toEye) < 0) n = -n;

                float wear = Fbm(p.xy * 23 + p.z * 17);
                float roughness = 0.5, metal = 0, coat = 0;

                if (material == MAT_POWDER)
                {
                    n = normalize(n + Wobble(p * 620) * 0.14);
                    roughness = 0.42 + 0.16 * wear;
                    base *= 0.86 + 0.28 * wear;
                }
                else if (material == MAT_LEATHER)
                {
                    float3 grain = Wobble(p * 330) + 0.5 * Wobble(p * 720);
                    n = normalize(n + grain * 0.15);
                    roughness = 0.52 + 0.2 * wear;
                    base *= 0.75 + 0.4 * wear + 0.25 * grain.x;
                }
                else if (material == MAT_GLOSS)
                {
                    roughness = 0.5;
                    coat = 1;
                    n = normalize(n + Wobble(p * 5) * 0.012);
                    if (outside)
                    {
                        // Panel joints and rivets, fading before they alias
                        bool wing = abs(p.x - _CockpitShield.x) > 0.62;
                        float2 q = wing ? float2(abs(p.x), p.z) : float2(p.z, p.x);
                        float2 cell = wing ? float2(0.46, 0.42) : float2(0.42, 10);
                        float2 toJoint = abs(frac(q / cell + 0.25) - 0.5) * cell;
                        float pixel = fwidth(q.x) + fwidth(q.y), visible = saturate(1.4 - pixel / 0.006);
                        float joint = min(toJoint.x, toJoint.y);
                        base *= 1 - 0.75 * visible * Line(joint, 0.0016, pixel * 0.5 + 0.0003);
                        float2 rivet = toJoint.x < toJoint.y ? float2(toJoint.x - 0.014, (frac(q.y / 0.032) - 0.5) * 0.032)
                                                             : float2(toJoint.y - 0.014, (frac(q.x / 0.032) - 0.5) * 0.032);
                        float head = length(rivet);
                        base *= 1 - 0.35 * visible * Line(head - 0.0034, 0.0008, pixel * 0.4 + 0.0002);
                        base *= 0.9 + 0.16 * wear;
                    }
                }
                else if (material == MAT_METAL)
                {
                    metal = 1;
                    roughness = 0.26 + 0.2 * wear;
                }
                else if (material == MAT_PLASTIC)
                {
                    n = normalize(n + Wobble(p * 900) * 0.05);
                    roughness = 0.34 + 0.12 * wear;
                }
                else if (material == MAT_PRINTED)
                {
                    base = UNITY_SAMPLE_TEX2D(_CockpitAtlas, i.uv).rgb;
                    coat = 0.6;
                    roughness = 0.6;
                }
                else if (material == MAT_HORIZON)
                {
                    base = ArtificialHorizon(i.uv);
                    coat = 0.6;
                    roughness = 0.6;
                }
                else if (material == MAT_MAP)
                {
                    base = 0.012;
                    glow = Styled(MovingMap(i.uv)) * 0.75;
                    coat = 0.8;
                }
                else if (material == MAT_LIT)
                {
                    float3 print = UNITY_SAMPLE_TEX2D(_CockpitAtlas, i.uv).rgb;
                    base = min(print, 0.5);
                    glow = print * saturate((print.r - print.b) * 2.2) * 1.1;
                    coat = 0.6;
                }
                else if (material == MAT_PFD || material == MAT_EICAS)
                {
                    base = 0.012;
                    glow = Styled(material == MAT_PFD ? Pfd(i.uv) : Eicas(i.uv)) * 0.8;
                    coat = 0.8;
                }
                else if (material == MAT_MCP)
                {
                    base = 0.01;
                    glow = Mcp(i.uv) * 1.2;
                    coat = 0.6;
                }
                else if (material == MAT_GLOW)
                {
                    glow = base * 1.2;
                    base *= 0.2;
                }
                else if (material == MAT_MATTE)
                {
                    roughness = 0.85;
                    if (outside) base *= 0.8 + 0.4 * wear;
                }
                else
                {
                    n = normalize(n + Wobble(p * 480) * 0.9);
                    roughness = 1;
                }

                // Less sky light reaches the foot wells and the panel under the glare shield.
                float open = 1;
                if (!outside)
                {
                    open = lerp(0.10, 1, smoothstep(-0.90, -0.30, p.y)) * _CockpitShield.w;
                    float across = p.x - _CockpitShield.x;
                    float underShield = _CockpitShield.y - _CockpitShield.z * across * across - p.y;
                    if (p.z > 0.60 && underShield > 0) open *= lerp(0.30, 1, smoothstep(0, 0.19, underShield));
                }

                float sun = outside ? 1 : SunVisibility(p);
                float3 toSun = _SunDir.xyz, h = normalize(toSun + toEye);
                float nl = saturate(dot(n, toSun)), nv = saturate(dot(n, toEye)) + 0.001, nh = saturate(dot(n, h)), vh = saturate(dot(toEye, h));
                float3 f0 = lerp(0.04, base, metal);

                float a2 = pow(roughness, 4), d = nh * nh * (a2 - 1) + 1, k = roughness * roughness * 0.5;
                float3 fresnel = f0 + (1 - f0) * pow(1 - vh, 5);
                float3 highlight = fresnel * a2 / (3.14159 * d * d * 4 * (nl * (1 - k) + k) * (nv * (1 - k) + k));
                float3 light = SunColor * nl * sun;
                float3 color = (base * (1 - metal) + min(highlight, 12) * 3.14159) * light;

                float3 ambient = lerp(float3(0.20, 0.20, 0.17), SkyFill, n.y * 0.5 + 0.5);
                color += base * (1 - metal) * ambient * open;
                float3 mirror = reflect(-toEye, n);
                float3 facing = f0 + (max(1 - roughness, f0) - f0) * pow(1 - nv, 5);
                color += facing * Surroundings(mirror, roughness) * open * (1 - 0.5 * roughness);

                // Clear lacquer or instrument glass
                if (coat > 0)
                {
                    float shine = coat * (0.04 + 0.96 * pow(1 - nv, 5));
                    float3 seen = outside ? Surroundings(mirror, 0.05) * 0.6 : Surroundings(mirror, 0.3) * 0.5 * open;
                    color = color * (1 - shine) + seen * shine;
                    color += coat * light * pow(nh, 900) * 14;
                }
                return Present(color + glow, 1);
            }
            ENDCG
        }
    }
}
