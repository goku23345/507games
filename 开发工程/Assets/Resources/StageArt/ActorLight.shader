Shader "UnderTheMask/ActorLight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _IsHero ("Hero", Float) = 0
        [PerRendererData] _OverheadHair ("Hair corner in overhead poses", Vector) = (0,0,0,0)
        [PerRendererData] _BladeLine ("Blade endpoints", Vector) = (0,0,0,0)
        _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _Flip ("Flip", Vector) = (1, 1, 1, 1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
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
            #pragma fragment ActorFrag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "ActorLight.cginc"

            half4 ActorFrag(ActorVarying i) : SV_Target
            {
                half4 pixel = SampleSpriteTexture(i.texcoord);
                half alpha = pixel.a * i.color.a;
                clip(alpha - .001);
                return half4(ShadeActor(i, pixel.rgb) * i.color.rgb * alpha, alpha);
            }
            ENDCG
        }
    }
}
