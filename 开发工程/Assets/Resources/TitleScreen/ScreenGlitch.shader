Shader "Hidden/UnderTheMask/ScreenGlitch"
{
    Properties
    {
        _MainTex ("Outgoing screen", 2D) = "white" {}
        _Glitch ("Strength, time, capture", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        ZWrite Off
        ZTest Always
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Glitch;

            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varying { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            Varying vert(Vertex v)
            {
                Varying o;
                o.position = UnityObjectToClipPos(v.position);
                o.uv = v.uv;
                return o;
            }

            float Noise(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            float4 frag(Varying i) : SV_Target
            {
                float2 uv = i.uv;
                float strength = _Glitch.x;
                float tick = floor(_Glitch.y * 30);
                float band = Noise(float2(floor(uv.y * 27), tick));
                float shift = (band - .5) * .21 * strength * step(.48, band);
                float fringe = (.004 + .020 * band) * strength;
                float2 captureUv = uv + float2(shift, 0);
                #if UNITY_UV_STARTS_AT_TOP
                captureUv.y = 1 - captureUv.y;
                #endif
                float3 capture = tex2D(_MainTex, saturate(captureUv)).rgb;
                capture.r = tex2D(_MainTex, saturate(captureUv + float2(fringe, 0))).r;
                capture.b = tex2D(_MainTex, saturate(captureUv - float2(fringe, 0))).b;

                float row = floor(uv.y * 162);
                float rowNoise = Noise(float2(row, tick + 19));
                float cell = Noise(float2(floor((uv.x + shift) * 43) + tick, row));
                float3 cyan = float3(.07, .79, .90);
                float3 magenta = float3(.88, .04, .52);
                float3 tone = lerp(cyan, magenta, step(.53, band));
                float fragments = step(.89 - strength * .20, cell) * step(.57, rowNoise);
                float tear = step(.88, band) * step(.56, cell);
                float scanline = .68 + .32 * step(.38, frac(uv.y * 290));
                float3 signal = (float3(.023, .011, .053) + tone * (.58 * fragments + .21 * tear)) * scanline;
                float takeover = smoothstep(.36, .96, strength);
                float3 color = lerp(capture * (1 - .42 * strength), signal, takeover);
                float alpha = saturate(takeover + (fragments * .67 + tear * .34) * strength);
                return lerp(float4(signal, alpha), float4(color, 1), _Glitch.z);
            }
            ENDCG
        }
    }
}
