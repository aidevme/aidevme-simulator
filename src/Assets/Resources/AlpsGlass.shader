// The canopy and the spinning propeller. Colour is premultiplied with alpha.
Shader "Alps/Glass"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "AlpsCommon.cginc"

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
                float3 uvMaterial : TEXCOORD2;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
                o.uvMaterial = float3(v.uv, v.color.a * 255);
                return o;
            }

            float4 Propeller(float2 uv)
            {
                float radius = length(uv);
                float blades = 0.5 + 0.5 * cos(atan2(uv.x, uv.y) * 3);
                float cover = (0.05 + 0.07 * blades * blades * blades) * smoothstep(1, 0.985, radius) * smoothstep(0.12, 0.2, radius) / (0.5 + radius);
                float tip = 0.6 * smoothstep(0.93, 0.95, radius);
                float3 color = lerp(float3(0.05, 0.05, 0.055), float3(0.75, 0.50, 0.05), tip);
                return float4(Present(color, 1).rgb * cover, cover);
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uvMaterial.xy;
                if (i.uvMaterial.z > 0.5) return Propeller(uv);

                float3 toEye = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal);
                float facing = abs(dot(n, toEye));
                float towardsSun = saturate(dot(-toEye, _SunDir.xyz));

                // Dust, wipe marks and fine scratches light up against the sun.
                float2 q = uv * float2(0.6, 1);
                float dust = smoothstep(0.82, 0.98, Noise(q * 260)) * 0.5 + smoothstep(0.90, 1, Noise(q * 90 + 13)) * 0.5;
                float wiped = Fbm(float2(q.x * 5 + q.y * 2, q.y * 1.3) * 3);
                float scratches = smoothstep(0.93, 1, Noise(float2(q.x * 12 + q.y * 5, q.y * 420 - q.x * 160)));
                float film = 0.006 + 0.010 * wiped + 0.022 * dust + 0.012 * scratches;
                float scatter = film * (0.25 + 1.6 * pow(towardsSun, 5) + 9 * pow(towardsSun, 60));

                // Faint reflection of the dark interior at grazing angles
                float mirror = 0.5 * pow(1 - facing, 4);
                float3 color = SunColor * scatter + float3(0.05, 0.055, 0.065) * mirror;
                return float4(Present(color, 1).rgb, saturate(0.02 + film + mirror * 0.55));
            }
            ENDCG
        }
    }
}
