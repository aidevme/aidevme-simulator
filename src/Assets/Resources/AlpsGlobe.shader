Shader "Alps/Globe"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }

        // The surface. The mesh is a unit sphere at the origin, so the position is also the normal.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            sampler2D _Ids;     // country number + 1, 0 = sea
            sampler2D _Land;    // 1 = land, with mip maps for a smooth coast
            sampler2D _Palette; // colour of each country number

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

            // 1 on lines at every whole number, for a value that changes by `width` per pixel.
            float Line(float value, float width)
            {
                return 1 - smoothstep(0, 1.5, abs(frac(value - 0.5) - 0.5) / max(width, 1e-6));
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.dir);
                float latitude = asin(n.y);
                // Longitude jumps at 180°. A second copy that jumps at 0° gives usable slopes there.
                float u = atan2(n.z, n.x) / (2 * UNITY_PI) + 0.5;
                float shifted = frac(u + 0.5) - 0.5;
                float2 uv = float2(u, latitude / UNITY_PI + 0.5);
                float2 dx = float2(abs(ddx(u)) < abs(ddx(shifted)) ? ddx(u) : ddx(shifted), ddx(uv.y));
                float2 dy = float2(abs(ddy(u)) < abs(ddy(shifted)) ? ddy(u) : ddy(shifted), ddy(uv.y));

                float land = tex2Dgrad(_Land, uv, dx, dy).r;
                land = saturate((land - 0.5) / max(fwidth(land), 1e-4) + 0.5);
                float id = floor(tex2Dlod(_Ids, float4(uv, 0, 0)).r * 255 + 0.5);
                float3 country = tex2Dlod(_Palette, float4((id + 0.5) / 256, 0.5, 0, 0)).rgb;

                // A grid line every 15 degrees on the sea.
                float2 grid = float2(u * 24, uv.y * 12);
                float2 gridWidth = float2(abs(dx.x) + abs(dy.x), abs(dx.y) + abs(dy.y)) * float2(24, 12);
                float lines = max(Line(grid.x, gridWidth.x) * step(abs(latitude), 1.4), Line(grid.y, gridWidth.y));
                float3 sea = float3(0.045, 0.10, 0.19) + lines * 0.05;

                float3 view = normalize(_WorldSpaceCameraPos - mul(unity_ObjectToWorld, float4(n, 1)).xyz);
                float facing = saturate(dot(n, view));
                float3 color = lerp(sea, country, land) * lerp(0.55, 1, facing);
                color += float3(0.25, 0.45, 0.85) * pow(1 - facing, 3) * 0.7;
                return float4(GammaToLinearSpace(color), 1);
            }
            ENDCG
        }

        // The glow of the atmosphere: the far side of a larger sphere, which shows only around the globe.
        Pass
        {
            Cull Front
            ZWrite Off
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
                float3 world : TEXCOORD1;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float4 shell = float4(vertex.xyz * 1.12, 1);
                o.pos = UnityObjectToClipPos(shell);
                o.dir = vertex.xyz;
                o.world = mul(unity_ObjectToWorld, shell).xyz;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float through = saturate(dot(normalize(i.dir), normalize(i.world - _WorldSpaceCameraPos)));
                float3 color = float3(0.25, 0.45, 0.85) * pow(saturate(through / 0.45), 4) * 0.55;
                return float4(GammaToLinearSpace(color), 1);
            }
            ENDCG
        }
    }
}
