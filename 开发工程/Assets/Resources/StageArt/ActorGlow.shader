Shader "UnderTheMask/ActorGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _IsHero ("Hero", Float) = 0
        [PerRendererData] _OverheadHair ("Hair corner in overhead poses", Vector) = (0,0,0,0)
        [PerRendererData] _BladeLine ("Blade endpoints", Vector) = (0,0,0,0)
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _BodyFlash ("Hit flash", Float) = 0
        [PerRendererData] _RiftCutoff ("Rift dissolve", Float) = 0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment Emission
            #include "UnitySprites.cginc"
            #include "ActorEmission.cginc"
            #include "BladeProfile.cginc"
            float4 _MainTex_TexelSize;
            half _BodyFlash, _RiftCutoff;
            half4 Emission(v2f i) : SV_Target
            {
                half4 pixel = SampleSpriteTexture(i.texcoord);
                half alpha = pixel.a * i.color.a * (1 - _RiftCutoff);
                // Keep enemy pink, enemy cyan and hero blade in independent channels.
                if (_IsHero > .5)
                {
                    half mask = HeroBladeEmission(i.texcoord * _MainTex_TexelSize.zw, pixel.rgb);
                    return half4(0, 0, mask * alpha, alpha);
                }
                half2 neon = ActorNeon(pixel.rgb);
                return half4(neon.yx * alpha * (1 - _BodyFlash), 0, alpha);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Blur
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float2 _ActorBlurStep;
            half4 Blur(v2f_img i) : SV_Target
            {
                float2 inner = _ActorBlurStep * 1.384615;
                float2 outer = _ActorBlurStep * 3.230769;
                half4 sum = tex2D(_MainTex, i.uv) * .227027;
                sum += (tex2D(_MainTex, i.uv + inner) + tex2D(_MainTex, i.uv - inner)) * .316216;
                sum += (tex2D(_MainTex, i.uv + outer) + tex2D(_MainTex, i.uv - outer)) * .070270;
                return sum;
            }
            ENDCG
        }
        Pass
        {
            Blend One One
            ColorMask RGB
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Composite
            #include "UnityCG.cginc"
            sampler2D _MainTex, _ActorWide, _ActorSoft, _ActorMask;
            half4 Composite(v2f_img i) : SV_Target
            {
                half3 inner = tex2D(_MainTex, i.uv).rgb;
                half3 spill = tex2D(_ActorWide, i.uv).rgb;
                half2 enemy = inner.rg * .82 + spill.rg * .93;
                half3 glow = enemy.x * half3(1, .05, .66) + enemy.y * half3(.03, .92, 1);
                // The blade has a broad, low-intensity halo. Keep its original
                // white and cyan pixels visible through the additive pass.
                half aura = inner.b * .055 + spill.b * .30 + tex2D(_ActorSoft, i.uv).b * .38;
                aura *= 1 - tex2D(_ActorMask, i.uv).b;
                return half4(glow + half3(.025, .76, 1) * aura, 0);
            }
            ENDCG
        }
    }
}
