Shader "Alps/GlobeLine"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Tint; // as on screen, not linear

            struct v2f
            {
                float4 pos : SV_POSITION;
                float facing : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                float3 world = mul(unity_ObjectToWorld, vertex).xyz;
                o.facing = dot(normalize(vertex.xyz), normalize(_WorldSpaceCameraPos - world));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // Lines fade out towards the edge of the globe, where they would bunch up.
                return float4(GammaToLinearSpace(_Tint.rgb), _Tint.a * smoothstep(0.0, 0.2, i.facing));
            }
            ENDCG
        }
    }
}
