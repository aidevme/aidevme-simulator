// The polished floor of the hangar and the dark wall behind it. The floor is drawn over the mirror
// images of the aircraft, which lie under it, and lets a part of them through.
Shader "Alps/Hangar"
{
    Properties
    {
        _Wall ("Wall instead of floor", Float) = 0
        _FloorY ("Height of the floor", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "AlpsCommon.cginc"
            #include "AlpsStudio.cginc"

            float _Wall, _FloorY;
            float4 _Stands[8];   // x and z of every aircraft, and the radius of its shadow
            float _StandCount;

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
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                if (_Wall > 0.5)
                {
                    float height = i.world.y - _FloorY;
                    float3 wall = lerp(HangarHaze, HangarDark, 1 - exp(-height * 0.55));
                    // Ribs of the wall, hardly visible.
                    wall *= 1 + 0.12 * smoothstep(0.42, 0.5, abs(frac(i.world.x / 2.4) - 0.5));
                    return float4(Film(wall), 1);
                }

                float3 toEye = _WorldSpaceCameraPos - i.world;
                float distance = length(toEye);
                toEye /= distance;

                // Concrete, worn a little unevenly, with a pool of light and a soft shadow under every aircraft.
                float wear = Fbm(i.world.xz * 0.9), grain = Noise(i.world.xz * 37);
                float pool = 0, shade = 1;
                for (int k = 0; k < 8; k++)
                {
                    if (k >= _StandCount) break;
                    float2 offset = i.world.xz - _Stands[k].xy;
                    float away = dot(offset, offset) / (_Stands[k].z * _Stands[k].z);
                    pool += exp(-away * 0.35);
                    shade *= 1 - 0.75 * exp(-away * 2.2);
                }
                float3 color = float3(0.085, 0.088, 0.095) * (0.8 + 0.4 * wear + 0.1 * grain) * (0.3 + 0.8 * pool) * shade;

                float3 mirrored = float3(-toEye.x, toEye.y, -toEye.z);
                mirrored.xz += (wear - 0.5) * 0.03;
                float edge = 0.04 + 0.96 * pow(1 - saturate(toEye.y), 5);
                color += Studio(normalize(mirrored), 0.03 + 0.08 * wear) * edge * lerp(1, shade, 0.5) * (1 - smoothstep(0.16, 0.3, toEye.y));

                float far = smoothstep(9, 28, distance);
                color = lerp(color, HangarHaze, far);
                return float4(Film(color), lerp(1 - edge * 0.75, 1, far));
            }
            ENDCG
        }
    }
}
