Shader "UnderTheMask/R07RiftEnergy"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _Flip ("Flip", Vector) = (1, 1, 1, 1)
        [PerRendererData] _RiftMode ("Effect", Float) = 0
        [PerRendererData] _RiftTime ("Time", Float) = 0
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
            #pragma vertex SpriteVert
            #pragma fragment Energy
            #include "UnitySprites.cginc"

            float _RiftMode, _RiftTime;
            static const float Tau = 6.2831853;
            static const float3 DeepViolet = float3(.17, .045, .35);
            static const float3 Violet = float3(.66, .25, .96);
            static const float3 HotViolet = float3(1, .77, 1);

            float Hash(float2 cell)
            {
                float3 h = frac(float3(cell.xyx) * .1031);
                h += dot(h, h.yzx + 31.32);
                return frac((h.x + h.y) * h.z);
            }

            float Grain(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f *= f * (3 - 2 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), f.x), f.y);
            }

            float Band(float value, float core, float edge)
            {
                return 1 - smoothstep(core, edge, abs(value));
            }

            float4 Portal(float2 p, float radius, float angle, float time)
            {
                float2 curl = p * 5 + float2(time * 1.4, -time * .8);
                float noise = Grain(curl);
                float rim = .57 + sin(angle * 5 - time * 9) * .045 + (noise - .5) * .16;
                float edge = radius - rim;
                float core = 1 - smoothstep(-.11, .015, edge);
                float spiral = sin(angle * 4 - radius * 29 + noise * 4 + time * 11);
                float veins = smoothstep(.68, .96, spiral) * smoothstep(.09, .45, radius) * core;
                float stroke = Band(edge, .009, .032);
                float glow = Band(edge, .055, .27) * (.44 + noise * .56);
                float fork = Band(edge - .10 - .02 * sin(angle * 19 - time * 19), .004, .016) *
                    smoothstep(.45, .85, sin(angle * 7 + time * 13));
                float fringe = smoothstep(.57, .76, Grain(curl * 2.4)) *
                    Band(edge - .15, .08, .23) * (1 - smoothstep(.78, .99, radius));
                float heat = saturate(stroke * .81 + fork * .70 + veins * .42 + glow * .17);
                float3 color = lerp(float3(.035, .014, .075), Violet, saturate(veins * 1.2 + glow * .52 + fringe));
                color = lerp(color, HotViolet, heat);
                return float4(color, saturate(core * .88 + glow * .51 + stroke + fork + fringe * .50));
            }

            float4 Crescent(float radius, float angle, float time)
            {
                float arc = frac(angle / Tau - time * 1.8);
                float taper = smoothstep(.065, .50, arc) * (1 - smoothstep(.70, .84, arc));
                float edge = radius - .64 - sin(angle * 2 + time) * .065;
                float curve = Band(edge, .024 + taper * .054, .08 + taper * .10) * taper;
                float tip = Band(edge, .008, .037) * smoothstep(.31, .75, arc) * taper;
                float filament = Band(edge + .17 + sin(angle * 4 - time * 9) * .03, .004, .025) * taper;
                return float4(lerp(Violet, HotViolet, saturate(tip * 1.6 + filament * .35)),
                    saturate(curve * .64 + tip + filament * .72));
            }

            float4 Smoke(float2 p, float radius, float time)
            {
                float2 parcel = p * 5.4 + float2(time * .73, -time * 2.6);
                float density = Grain(parcel) * .62 + Grain(parcel * 2.13 + 12.73) * .38;
                float cloud = smoothstep(.27, .70, density - radius * .17) * (1 - smoothstep(.49, 1, radius));
                float grain = Hash(floor(p * 28 + float2(time * -6, time * -23)));
                float flecks = smoothstep(.92, .99, grain) * smoothstep(.16, .53, density) *
                    (1 - smoothstep(.63, 1, radius));
                float rim = smoothstep(.31, .50, density) * (1 - smoothstep(.49, .62, density));
                float3 color = lerp(float3(.027, .013, .055), DeepViolet, rim * .74);
                return float4(lerp(color, HotViolet, flecks * .82), saturate(cloud * .85 + flecks * .72));
            }

            float4 Burst(float2 p, float radius, float angle, float time)
            {
                float arms = pow(saturate(.56 + .44 * cos(angle * 7 + step(.50, Grain(p * 10)) * 1.8 + time * 7)), 6);
                float bolts = arms * (1 - smoothstep(.23, .93, radius));
                float center = 1 - smoothstep(.06, .46, radius);
                float sheen = Band(radius - .38 + cos(angle * 4) * .065, .004, .08);
                return float4(lerp(Violet, float3(1, .91, 1), saturate(center * .95 + bolts)),
                    saturate(center * .97 + bolts * .89 + sheen * .63));
            }

            float4 Streak(float2 p, float time)
            {
                float nose = 1 - smoothstep(.59, 1, p.x);
                float tail = smoothstep(-1, .50, p.x) * nose;
                float wobble = sin(p.x * 7 + time * 24) * .12;
                float body = Band(p.y + wobble, .03, .17 + tail * .36) * tail;
                float bolt = Band(p.y + wobble, .008, .095) * tail;
                float ribbon = Band(p.y - .39 * sin(p.x * 4.6 + time * 15), .01, .055) * tail;
                float sparks = step(.94, Hash(floor(p * 30 - float2(time * 50, 0)))) * tail *
                    (1 - smoothstep(.25, .93, abs(p.y)));
                return float4(lerp(Violet, HotViolet, saturate(bolt * 1.5 + sparks)),
                    saturate(body * .64 + bolt + ribbon * .73 + sparks * .55));
            }

            fixed4 Energy(v2f input) : SV_Target
            {
                float2 sampleUV = (floor(input.texcoord * 128) + .5) / 64 - 1;
                float radius = length(sampleUV);
                float angle = atan2(sampleUV.y, sampleUV.x);
                float4 effect;
                if (_RiftMode < .5) effect = Portal(sampleUV, radius, angle, _RiftTime);
                else if (_RiftMode < 1.5) effect = Crescent(radius, angle, _RiftTime);
                else if (_RiftMode < 2.5) effect = Smoke(sampleUV, radius, _RiftTime);
                else if (_RiftMode < 3.5) effect = Burst(sampleUV, radius, angle, _RiftTime);
                else if (_RiftMode < 4.5) effect = Streak(sampleUV, _RiftTime);
                else effect = float4(.016, .008, .026, (1 - smoothstep(.49, .96, radius)) * .86);
                float alpha = effect.a * input.color.a;
                return fixed4(effect.rgb * input.color.rgb * alpha, alpha);
            }
            ENDCG
        }
    }
}
