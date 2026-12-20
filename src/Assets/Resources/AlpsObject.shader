// Vertex-coloured scenery: trees, houses, the wingman. Colours are authored in sRGB; alpha 0 glows.
Shader "Alps/Object"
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

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 color : TEXCOORD2;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
                o.color = float4(v.color.rgb * v.color.rgb, v.color.a);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 normal = normalize(i.normal);
                float2 uv = (i.world.xz + _MapOrigin.xz) / _MapSize.x;
                float shadow = UNITY_SAMPLE_TEX2D(_Surface, uv).b;
                float3 light = SunColor * saturate(dot(normal, _SunDir.xyz)) * shadow
                             + SkyFill * (0.6 + 0.4 * normal.y);
                return Present(Haze(i.color.rgb * lerp(2.2, light, i.color.a), i.world), 1);
            }
            ENDCG
        }
    }
}
