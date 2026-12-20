// Draws the cockpit as seen from the sun. Keeps the distance of the surface nearest to the sun,
// using a "max" blend so that no depth buffer is needed. Drawn by Cockpit.cs.
Shader "Alps/CockpitShadow"
{
    SubShader
    {
        Pass
        {
            Cull Off
            ZTest Always
            ZWrite Off
            BlendOp Max
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            float4 _ShadowRight, _ShadowUp, _ShadowToSun; // axes in cockpit space, scaled; w = offset

            struct v2f
            {
                float4 pos : SV_POSITION;
                float towardsSun : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = float4(dot(vertex.xyz, _ShadowRight.xyz) + _ShadowRight.w, dot(vertex.xyz, _ShadowUp.xyz) + _ShadowUp.w, 0.5, 1);
                o.towardsSun = dot(vertex.xyz, _ShadowToSun.xyz) + _ShadowToSun.w;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                return float4(i.towardsSun, 0, 0, 1);
            }
            ENDCG
        }
    }
}
