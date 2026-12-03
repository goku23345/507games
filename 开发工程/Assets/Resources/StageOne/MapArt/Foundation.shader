Shader "UnderTheMask/StageOneFoundation"
{
    Properties
    {
        [PerRendererData] _MainTex ("Foreground sprite", 2D) = "white" {}
        _Shadow ("Depth shadow", Color) = (.035, .025, .067, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            half4 _Shadow;

            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varying { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            Varying vert(Vertex v)
            {
                Varying o;
                o.position = UnityObjectToClipPos(v.position);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varying i) : SV_Target
            {
                float depth = saturate(1.0 - i.uv.y);
                // Mirror the last rows so the supporting wall meets the foreground seam.
                float repeat = 1.0 - abs(frac(depth * 3.0) * 2.0 - 1.0);
                float row = (2.5 + repeat * 21.0) * _MainTex_TexelSize.y;
                half4 wall = tex2D(_MainTex, float2(i.uv.x, row));
                half shade = smoothstep(0.0, .78, depth);
                wall.rgb = lerp(wall.rgb, _Shadow.rgb, shade * .84);
                // Keep the gap open at the ledge, then recede into shadow below.
                half gapShadow = smoothstep(0.0, .53, depth) * (1.0 - wall.a);
                return half4(wall.rgb * wall.a + _Shadow.rgb * gapShadow, wall.a + gapShadow);
            }
            ENDCG
        }
    }
}
