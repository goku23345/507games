Shader "UnderTheMask/D1Hinges"
{
    Properties
    {
        [PerRendererData] _MainTex ("Closed entrance", 2D) = "white" {}
        _OpenTex ("Open entrance", 2D) = "white" {}
        _DoorLight ("Ambient light", Color) = (1,1,1,1)
        _Opening ("Swing", Range(0,1)) = 0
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
            #pragma vertex SpriteVert
            #pragma fragment frag
            #include "UnitySprites.cginc"

            sampler2D _OpenTex;
            float _Opening;
            half4 _DoorLight;

            half4 frag(v2f i) : SV_Target
            {
                // The two original 264 x 203 poses share the same frame and centre seam.
                float2 size = float2(264, 203);
                float2 p = floor(float2(i.texcoord.x, 1 - i.texcoord.y) * size) + .5;
                half4 closed = tex2D(_MainTex, i.texcoord);
                if (_Opening <= 0 || p.x < 22 || p.x >= 243 || p.y < 21)
                    return half4(closed.rgb * _DoorLight.rgb * closed.a, closed.a);

                // Fold both leaves into the same hinge-to-latch coordinates. Leave the
                // staircase visible through the growing gap, including the sloped sill.
                float side = p.x < 134 ? 1 : -1;
                float hinge = side > 0 ? 22 : 243;
                float latch = side > 0 ? 79 : 190;
                float handle0 = side > 0 ? 118 : 148;
                float handle1 = side > 0 ? 64 : 205;
                float swing = smoothstep(0, 1, _Opening);
                float end = lerp(134, latch, swing);
                float handle = lerp(handle0, handle1, swing);
                bool beforeHandle = (p.x - handle) * side < 0;
                float u = beforeHandle ? (p.x - hinge) / (handle - hinge) : (p.x - handle) / (end - handle);
                float x0 = beforeHandle ? lerp(hinge, handle0, u) : lerp(handle0, 134, u);
                float x1 = beforeHandle ? lerp(hinge, handle1, u) : lerp(handle1, latch, u);
                float depth = saturate(((x1 - hinge) * side - 16.0) / 40);
                float top = 23 + 25 * depth;
                float bottom = 201 - 18 * depth;
                float lo = lerp(21, top, swing);
                float hi = lerp(203, bottom, swing);
                if ((p.x - end) * side > 0 || p.y < lo || p.y > hi) return 0;

                // Keep the handles registered to each other as the far edge recedes.
                float h1 = 118;
                float h = lerp(136, h1, swing);
                bool above = p.y < h;
                float v = above ? (p.y - lo) / (h - lo) : (p.y - h) / (hi - h);
                float y0 = above ? lerp(21, 136, v) : lerp(136, 203, v);
                float y1 = above ? lerp(top, h1, v) : lerp(h1, bottom, v);
                half3 a = tex2D(_MainTex, float2(x0, 203 - y0) / size).rgb;
                half3 b = tex2D(_OpenTex, float2(x1, 203 - y1) / size).rgb;
                return half4(lerp(a, b, swing) * _DoorLight.rgb, 1);
            }
            ENDCG
        }
    }
}
