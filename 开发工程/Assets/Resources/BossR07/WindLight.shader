Shader "UnderTheMask/WindLight"
{
    Properties {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off
        Blend One One
        Pass {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment WindSlash
            #include "UnitySprites.cginc"
            fixed4 WindSlash(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.texcoord);
                float value = max(tex.r, max(tex.g, tex.b));
                float3 violet = lerp(float3(.34,.07,.82), float3(.78,.46,1), smoothstep(.10,.70,value));
                float3 core = lerp(violet, float3(1,.92,1), smoothstep(.68,.95,value));
                float glow = saturate(tex.a * 1.45) * i.color.a;
                return fixed4(core * glow, 0);
            }
            ENDCG
        }
    }
}
