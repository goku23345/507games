Shader "Hidden/UnderTheMask/TitleMotion"
{
    Properties
    {
        _MainTex ("Artwork", 2D) = "white" {}
        _Shape ("Pattern boundary", 2D) = "white" {}
        _Motion ("Mode and timing", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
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

            sampler2D _MainTex, _Shape;
            float4 _Motion;

            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varying { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            Varying vert(Vertex v)
            {
                Varying o;
                o.position = UnityObjectToClipPos(v.position);
                o.uv = v.uv;
                return o;
            }

            float Noise(float n)
            {
                return frac(sin(n * 127.1) * 43758.5453);
            }

            float4 PatternSample(float2 sampleUv, float2 uv, float4 stationary)
            {
                float inside = step(0, sampleUv.x) * step(sampleUv.x, 1) * step(0, sampleUv.y) * step(sampleUv.y, 1);
                float mask = tex2D(_Shape, uv).a * tex2D(_Shape, sampleUv).a * inside;
                return lerp(stationary, tex2D(_MainTex, sampleUv), mask);
            }

            float4 frag(Varying i) : SV_Target
            {
                float2 uv = i.uv;
                float4 art = tex2D(_MainTex, uv);
                if (_Motion.x < 1.5)
                {
                    float flow = frac(_Motion.y * .43);
                    float2 direction = float2(-.075, .095);
                    float2 wave = float2(sin(uv.y * 13 + _Motion.y * 2.5) * .009, 0);
                    float4 first = PatternSample(uv + direction * flow + wave, uv, art);
                    float4 second = PatternSample(uv + direction * (flow - 1) + wave, uv, art);
                    art = lerp(art, lerp(first, second, smoothstep(.35, 1, flow)), _Motion.z);
                }
                else if (_Motion.x < 2.5)
                {
                    float gate = _Motion.z;
                    float tick = floor(_Motion.y * 26);
                    float seed = floor(uv.y * 46) + tick * 47;
                    float slice = step(.76, Noise(seed));
                    float shift = (Noise(seed + 7) - .5) * .055 * slice * gate;
                    float2 sampleUv = uv + float2(shift, 0);
                    float4 shifted = tex2D(_MainTex, sampleUv);
                    float fringe = .006 * gate * slice;
                    shifted.r = tex2D(_MainTex, sampleUv + float2(fringe, 0)).r;
                    shifted.b = tex2D(_MainTex, sampleUv - float2(fringe, 0)).b;
                    art = lerp(art, shifted, slice * gate);

                    float2 cell = floor(uv * float2(116, 168));
                    float cellSeed = dot(cell, float2(19, 71)) + tick * 137;
                    float grain = step(lerp(.97, .79, slice), Noise(cellSeed));
                    float hue = Noise(cellSeed + 11);
                    float3 color = lerp(float3(.08, .91, 1), float3(1, .09, .76), step(.4, hue));
                    color = lerp(color, float3(.68, 1, .14), step(.82, hue));
                    art.rgb = lerp(art.rgb, color, grain * gate * .72);
                    art.a *= step(0, sampleUv.x) * step(sampleUv.x, 1);
                }
                else if (_Motion.x < 3.5)
                {
                    float band = uv.x - uv.y * .38 - _Motion.w;
                    float sheen = pow(saturate(1 - abs(band) * 11), 3);
                    float lightness = max(art.r, max(art.g, art.b));
                    art.rgb += float3(.26, .15, .32) * sheen * lightness * _Motion.z;
                }
                else
                {
                    float axis = (uv.x + (1 - uv.y) * .24) / 1.24;
                    float scan = lerp(-.03, 1.07, _Motion.w);
                    float distance = scan - axis;
                    float reveal = smoothstep(-.018, .041, distance);
                    float edge = 1 - smoothstep(.012, .079, abs(distance));
                    float row = floor(uv.y * 51) + floor(_Motion.y * 24) * 97;
                    float offset = (Noise(row) - .5) * .030 * edge;
                    float fringe = .009 * edge;
                    float3 split = tex2D(_MainTex, uv + float2(offset, 0)).rgb;
                    split.r = tex2D(_MainTex, uv + float2(offset + fringe, 0)).r;
                    split.b = tex2D(_MainTex, uv + float2(offset - fringe, 0)).b;
                    float3 flash = lerp(float3(.09, .70, 1), float3(1, .15, .69), saturate(1 - uv.y));
                    art.rgb = lerp(art.rgb, split, edge * .46) + flash * edge * .36;
                    art.a *= reveal;
                }
                return art;
            }
            ENDCG
        }
    }
}
