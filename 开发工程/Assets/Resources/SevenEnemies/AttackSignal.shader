Shader "UnderTheMask/AttackSignal"
{
    Properties {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        _Outline ("Outline width", Float) = 0
        [PerRendererData] _Frame ("Frame bounds", Vector) = (0,0,1,1)
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment Signal
            #include "UnitySprites.cginc"
            float4 _MainTex_TexelSize, _Frame;
            float _Outline;

            float coverage(float2 uv)
            {
                float2 inset = _MainTex_TexelSize.xy * .5;
                return tex2D(_MainTex, clamp(uv, _Frame.xy + inset, _Frame.zw - inset)).a;
            }

            fixed4 Signal(v2f i) : SV_Target
            {
                float2 uv = i.texcoord;
                fixed4 tex = tex2D(_MainTex, uv);
                if (_Outline > 0)
                {
                    float2 d = _MainTex_TexelSize.xy * _Outline;
                    float edge = max(max(coverage(uv+d), coverage(uv-d)), max(coverage(uv+float2(d.x,-d.y)), coverage(uv-float2(d.x,-d.y))));
                    edge = max(edge, max(max(coverage(uv+float2(d.x,0)), coverage(uv-float2(d.x,0))), max(coverage(uv+float2(0,d.y)), coverage(uv-float2(0,d.y)))));
                    float a = smoothstep(.15,.65,edge) * (1-tex.a);
                    return fixed4(i.color.rgb*a,a);
                }
                float light = max(tex.r, max(tex.g,tex.b));
                float3 color = i.color.rgb * lerp(.32,1,light);
                color = lerp(color, 1, .65 * smoothstep(.74,1,min(tex.r,min(tex.g,tex.b))));
                float alpha = tex.a*i.color.a;
                return fixed4(color*alpha,alpha);
            }
            ENDCG
        }
    }
}
