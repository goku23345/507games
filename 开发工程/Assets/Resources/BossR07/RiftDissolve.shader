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
        [PerRendererData] _BodyFlash ("Body Hit Flash", Range(0, 1)) = 0
        [PerRendererData] _PhaseGlow ("Phase Two Glow", Range(0, 1)) = 0
        [PerRendererData] _PhaseFrame ("Phase Sprite Bounds", Vector) = (0, 0, 1, 1)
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
            #pragma target 3.0
            #pragma vertex ActorVert
            #pragma fragment RiftSprite
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "../StageArt/ActorLight.cginc"
            float _RiftCutoff, _RiftCharge, _RiftEcho;
            float4 _RiftRegion, _PhaseFrame;
            float _PhaseGlow, _BodyFlash;

            float NeighborAlpha(float2 uv, float2 offset)
            {
                return SampleSpriteTexture(clamp(uv + offset, _PhaseFrame.xy, _PhaseFrame.zw)).a;
            }

            float HaloCoverage(float2 uv, float radius)
            {
                float2 stepUV = _MainTex_TexelSize.xy * radius;
                return max(max(NeighborAlpha(uv, float2(stepUV.x, 0)), NeighborAlpha(uv, float2(-stepUV.x, 0))),
                           max(NeighborAlpha(uv, float2(0, stepUV.y)), NeighborAlpha(uv, float2(0, -stepUV.y))));
            }

            fixed4 RiftSprite(ActorVarying input) : SV_Target
            {
                fixed4 pixel = SampleSpriteTexture(input.texcoord) * input.color;
                if (_Room.z > 0 && _RiftEcho < .5 && _BodyFlash < .5)
                    pixel.rgb = ShadeActor(input, pixel.rgb);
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
                if (_BodyFlash > .5) return fixed4(alpha, alpha, alpha, alpha);
                if (_PhaseGlow > .5)
                {
                    float pulse = .90 + .10 * sin(_Time.y * 3.2);
                    float luminance = dot(pixel.rgb, float3(.30, .59, .11));
                    color += float3(.27, .035, .42) * (.45 + luminance) * pulse;
                    float inner = HaloCoverage(input.texcoord, 1.5);
                    float outer = HaloCoverage(input.texcoord, 3.5);
                    float halo = max(inner * .82, outer * .30) * pulse * input.color.a;
                    halo *= visible * (1 - _RiftCutoff) * (1 - pixel.a);
                    float3 violet = lerp(float3(.46, .13, .95), float3(.88, .48, 1), inner);
                    return fixed4(color * alpha + violet * halo, alpha + halo);
                }
                return fixed4(color * alpha, alpha);
            }
            ENDCG
        }
    }
}
