// Vertex-coloured models in the hangar, lit by its lamps. Colours are authored in sRGB.
// The alpha is the material: 1 gloss paint, 0.75 glass, 0.5 bare metal, 0.25 cloth or rubber, 0 glows.
Shader "Alps/Model"
{
    Properties
    {
        _Mirror ("Mirror image in the floor", Float) = 0
        _FloorY ("Height of the floor", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "AlpsStudio.cginc"

            float _Mirror, _FloorY;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 color : TEXCOORD2;
            };

            v2f vert(float4 vertex : POSITION, float3 normal : NORMAL, float4 color : COLOR)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1)).xyz;
                o.pos = UnityObjectToClipPos(vertex);
                o.normal = mul((float3x3)unity_ObjectToWorld, normal);
                o.color = float4(color.rgb * color.rgb, color.a);
                return o;
            }

            float Shine(float3 normal, float3 toEye, float roughness)
            {
                float3 middle = normalize(LampDir + toEye);
                float a = roughness * roughness, d = saturate(dot(normal, middle));
                float spread = d * d * (a * a - 1) + 1;
                return a * a / (3.14159 * spread * spread) * saturate(dot(normal, LampDir));
            }

            float4 frag(v2f i) : SV_Target
            {
                // The mirror image ends at the floor and fades below it.
                float depth = _FloorY - i.world.y;
                if (_Mirror > 0.5) clip(depth);

                float3 toEye = normalize(_WorldSpaceCameraPos - i.world);
                float3 normal = normalize(i.normal);
                if (dot(normal, toEye) < 0) normal = -normal;
                float3 base = i.color.rgb;
                float material = i.color.a;

                float facing = saturate(dot(normal, toEye));
                float edge = pow(1 - facing, 5);
                float3 mirrored = reflect(-toEye, normal);
                float3 light = LampColor * saturate(dot(normal, LampDir))
                             + lerp(float3(0.05, 0.05, 0.06), float3(0.26, 0.30, 0.40), smoothstep(-1, 1, normal.y))
                             + float3(0.10, 0.12, 0.16) * saturate(-normal.z);   // daylight from the gate

                float3 color;
                if (material > 0.875)
                {
                    // Paint under a clear coat.
                    color = base * light + Studio(mirrored, 0.01) * (0.045 + 0.955 * edge)
                          + LampColor * Shine(normal, toEye, 0.16) * 0.05;
                }
                else if (material > 0.625)
                {
                    color = base * light * 0.4 + Studio(mirrored, 0) * (0.1 + 0.9 * edge) * 1.3
                          + LampColor * Shine(normal, toEye, 0.08) * 0.08;
                }
                else if (material > 0.375)
                {
                    float3 tint = lerp(base, 1, edge);
                    color = tint * (Studio(mirrored, 0.07) * 1.2 + LampColor * Shine(normal, toEye, 0.3) * 0.6) + base * light * 0.12;
                }
                else if (material > 0.125)
                {
                    color = base * light + Studio(mirrored, 0.5) * 0.05 + LampColor * Shine(normal, toEye, 0.55) * 0.03;
                }
                else
                {
                    color = base * 2.2;
                }

                color = Film(color);
                if (_Mirror > 0.5) color *= exp(-depth * 2.5);
                return float4(color, 1);
            }
            ENDCG
        }
    }
}
