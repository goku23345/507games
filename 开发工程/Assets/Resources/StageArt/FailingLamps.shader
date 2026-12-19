Shader "UnderTheMask/FailingLamps"
{
    Properties
    {
        [PerRendererData] _MainTex ("Room sprite", 2D) = "white" {}
        _Strip ("Loading bay fixture source", 2D) = "black" {}
        [PerRendererData] _TubeOff ("Doorway tube off", Float) = 0
        [PerRendererData] _DoorTube ("Doorway tube in pixels", Vector) = (0,0,0,0)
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
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local __ MOUNT_STRIPS SCENERY
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Strip;
            float4 _MainTex_TexelSize, _Strip_TexelSize;
            #include "LampField.cginc"

            #if defined(SCENERY)
                // The blade grazes the metal lip. Spread a weaker reflection down the face.
                float4 _DoorTube;
                half _TubeOff;
                float4 _BladeBounce[3];
                half ReflectedLight(float2 world, float4 samplePoint)
                {
                    float2 d = world - samplePoint.xy;
                    float depth = max(0, -d.y);
                    float along = d.x * d.x * samplePoint.w;
                    float across = depth * depth;
                    float stripe = exp2(-along * 2.3 - across * 150);
                    float scatter = exp2(-along * 1.35 - across * 26);
                    return samplePoint.z * (.62 * stripe + .38 * scatter) * (1 - smoothstep(.005, .045, d.y));
                }
            #endif

            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varying { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };

            Varying vert(Vertex v)
            {
                Varying o;
                o.position = UnityObjectToClipPos(v.position);
                o.uv = v.uv;
                o.world = mul(unity_ObjectToWorld, v.position).xy;
                return o;
            }

            half4 frag(Varying i) : SV_Target
            {
                half4 wall = tex2D(_MainTex, i.uv);
                #if defined(SCENERY)
                    float2 px = floor(RoomPixels(i.world)) + .5;
                #else
                    float2 px = floor(float2(i.uv.x, 1 - i.uv.y) * _MainTex_TexelSize.zw) + .5;
                #endif
                float4 lamp;
                float power;
                float2 d = FixtureOffset(px, lamp, power);
                float loss = 1 - power;
                float down = max(0, d.y);
                float beam = LampBeam(d, lamp.z);
                float pool = LampPool(beam, down, power);
                half luma = dot(wall.rgb, half3(.26, .57, .17));

                #if defined(SCENERY)
                    if (_DoorTube.z > 0 && _TubeOff > .5)
                    {
                        float2 local = float2(i.uv.x, 1 - i.uv.y) * _MainTex_TexelSize.zw;
                        float2 distance = abs(local - _DoorTube.xy);
                        float rim = length(max(distance - _DoorTube.zw, 0));
                        float glass = 1 - smoothstep(0, 2, rim);
                        float haze = 1 - smoothstep(0, 72, rim);
                        // Suppress the baked magenta around the unpowered tube.
                        half tint = max(0, wall.r - (1.2 * wall.g + .025));
                        wall.rgb -= min(wall.rgb, half3(1, .12, .52) * haze * tint);
                        wall.rgb = lerp(wall.rgb, half3(.12, .10, .19), glass);
                        luma = dot(wall.rgb, half3(.26, .57, .17));
                    }
                    // The walkable edges keep a minimum contrast even in a dead bay.
                    float edge = smoothstep(.58, .93, max(wall.r, wall.g));
                    half3 steel = lerp(wall.rgb, luma * half3(.79, .87, 1.25), .23);
                    half3 lit = steel * (half3(.52, .57, .65) + .14 * edge + pool * half3(.33, .23, .27));
                    if (_DoorTube.z > 0 && _TubeOff < .5)
                    {
                        float2 local = float2(i.uv.x, 1 - i.uv.y) * _MainTex_TexelSize.zw;
                        float rim = length(max(abs(local - _DoorTube.xy) - _DoorTube.zw, 0));
                        lit *= 1 + .18 * (1 - smoothstep(0, 44, rim));
                    }
                    float floorBand = 1 - smoothstep(0, 19, abs(px.y - _Room.w));
                    lit += half3(.09, .044, .11) * pool * floorBand;
                    half bounce = 0;
                    [unroll] for (int n = 0; n < 3; n++)
                        bounce += ReflectedLight(i.world, _BladeBounce[n]);
                    lit = lerp(lit, lit * half3(.35, .85, .85) + half3(.035, .79, .66),
                        saturate(bounce * (.34 + .13 * edge)));
                #else
                    float2 rim = max(abs(d) - lamp.zw, 0);
                    float core = 1 - smoothstep(0, 3, length(rim));
                    float2 uvGlow = rim / float2(42, 34);
                    float glow = exp2(-dot(uvGlow, uvGlow));
                    float spill = beam * (1 - smoothstep(0, clamp(4 * lamp.z, 105, 350), down));
                    #if defined(MOUNT_STRIPS)
                        float2 uv = (float2(585, 131) + d) * _Strip_TexelSize.xy;
                        half3 strip = tex2D(_Strip, float2(uv.x, 1 - uv.y)).rgb;
                        float housing = step(abs(d.x), 55) * step(abs(d.y + 7), 16);
                        wall.rgb = lerp(wall.rgb, strip, housing);
                    #endif
                    // De-emphasise the original baked magenta on a dead fixture,
                    // leaving a cold metal casing and a faint non-emissive glass tube.
                    float footprint = (1 - smoothstep(lamp.z, lamp.z + 95, abs(d.x))) *
                        (1 - smoothstep(40, 170, abs(d.y)));
                    #if !defined(MOUNT_STRIPS)
                        // Remove magenta painted into the original texture without
                        // blacking out the shadow detail below a dead tube.
                        float redSpill = max(0, wall.r - (1.18 * wall.g + .025));
                        wall.rgb -= min(wall.rgb, half3(1, .11, .49) * redSpill) * footprint * loss;
                    #endif
                    luma = dot(wall.rgb, half3(.26, .57, .17));
                    half3 steel = lerp(wall.rgb, luma * half3(.72, .94, 1.26), .32);
                    half3 lit = steel * half3(.396, .46, .49);
                    half3 hue = half3(.72, .32, .94);
                    lit += half3(.118, .063, .18) * pool * (.48 + luma);
                    lit += hue * power * (.31 * glow + .17 * spill);
                    half3 glass = half3(.079, .069, .132);
                    lit = lerp(lit, lerp(glass, wall.rgb, power), core);
                #endif
                return half4(lit * wall.a, wall.a);
            }
            ENDCG
        }
    }
}
