Shader "UnderTheMask/R07RiftDissolve"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _Flip ("Flip", Vector) = (1, 1, 1, 1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [PerRendererData] _RiftCutoff ("Dissolve", Range(0, 1)) = 0
        [PerRendererData] _RiftCharge ("Glow", Range(0, 1)) = 0
        [PerRendererData] _RiftEcho ("Echo", Range(0, 1)) = 0
        [PerRendererData] _RiftRegion ("Sprite Region", Vector) = (0, 1, 0, 0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment RiftSprite
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            float4 _MainTex_TexelSize;
            float _RiftCutoff, _RiftCharge, _RiftEcho;
            float4 _RiftRegion;

            fixed4 RiftSprite(v2f input) : SV_Target
            {
                fixed4 pixel = SampleSpriteTexture(input.texcoord) * input.color;
                float2 pixelIndex = input.texcoord * _MainTex_TexelSize.zw;
                float2 cell = floor(pixelIndex / float2(3, 2));
                float coarse = frac(sin(dot(cell, float2(27.63, 91.73))) * 43758.5453);
                float fine = frac(sin(dot(floor(pixelIndex), float2(61.27, 38.4))) * 15487.3);
                float grain = lerp(coarse, fine, .22);
                float height = saturate((input.texcoord.y - _RiftRegion.x) * _RiftRegion.y);
                float cut = saturate(_RiftCutoff + (height - .46) * .49 * sin(_RiftCutoff * 3.14159));
                float visible = step(cut, grain);
                float spark = (1 - smoothstep(.015, .18, grain - cut)) * smoothstep(.05, .55, cut);
                float3 charged = pixel.rgb * float3(.40, .24, .67) + float3(.105, .055, .20);
                float3 color = lerp(lerp(pixel.rgb, charged, _RiftCharge), float3(.89, .48, 1), spark);
                color = lerp(color, input.color.rgb * (.51 + .49 * step(.36, pixel.r)), _RiftEcho);
                float alpha = pixel.a * visible;
                return fixed4(color * alpha, alpha);
            }
            ENDCG
        }
    }
}
