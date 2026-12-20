// Textured surfaces of the airport: pavement, markings and buildings. The texture repeats;
// its alpha says how much the surface mirrors the sky. Vertex colours tint it, authored in sRGB.
Shader "Alps/Surface"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Bias ("Depth bias, negative for layers on the ground", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            Offset [_Bias], [_Bias]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "AlpsCommon.cginc"

            sampler2D _MainTex;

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
                float3 color : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
                o.color = v.color.rgb * v.color.rgb;
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 toEye = normalize(_WorldSpaceCameraPos - i.world);
                float3 normal = normalize(i.normal);
                if (dot(normal, toEye) < 0) normal = -normal;
                float4 paint = tex2D(_MainTex, i.uv);

                float2 uv = (i.world.xz + _MapOrigin.xz) / _MapSize.x;
                float shadow = UNITY_SAMPLE_TEX2D(_Surface, uv).b;
                float3 light = SunColor * saturate(dot(normal, _SunDir.xyz)) * shadow
                             + SkyFill * (0.6 + 0.4 * normal.y);
                float3 color = paint.rgb * i.color * light;

                // Glass shows the sky, most of all at a flat angle, and a glint of the sun.
                float3 mirrored = reflect(-toEye, normal);
                float3 sky = Sky(normalize(float3(mirrored.x, max(mirrored.y, 0.02), mirrored.z))) * 1.05;
                sky += SunColor * pow(saturate(dot(mirrored, _SunDir.xyz)), 300) * 6 * shadow;
                float amount = paint.a * lerp(0.22, 1, pow(1 - saturate(dot(normal, toEye)), 3));
                color = lerp(color, sky, amount);
                return Present(Haze(color, i.world), 1);
            }
            ENDCG
        }
    }
}
