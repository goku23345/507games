#ifndef UTM_ACTOR_LIGHT
#define UTM_ACTOR_LIGHT
#include "UnitySprites.cginc"
#include "LampField.cginc"
#include "ActorEmission.cginc"
#include "BladeProfile.cginc"

float4 _MainTex_TexelSize;

struct ActorVarying
{
    float4 vertex : SV_POSITION;
    half4 color : COLOR;
    float2 texcoord : TEXCOORD0;
    float2 roomPx : TEXCOORD1;
    float2 texel : TEXCOORD2;
    UNITY_VERTEX_OUTPUT_STEREO
};

ActorVarying ActorVert(appdata_t input)
{
    ActorVarying o;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    input.vertex = UnityFlipSprite(input.vertex, _Flip);
    o.vertex = UnityObjectToClipPos(input.vertex);
    o.roomPx = RoomPixels(mul(unity_ObjectToWorld, input.vertex).xy);
    o.texcoord = input.texcoord;
    o.texel = _MainTex_TexelSize.xy * _Flip;
    o.color = input.color * _Color * _RendererColor;
    return o;
}

half3 ShadeActor(ActorVarying i, half3 albedo)
{
    float4 lamp;
    float power;
    float2 d = FixtureOffset(i.roomPx, lamp, power);
    float beam = LampBeam(d, lamp.z);
    float intensity = .32 * beam * power + .68 * LampPool(beam, d.y, power);

    // Read a local relief from the silhouette and the painted value steps. Stay on
    // source texels so the fine highlights move with a pose, not with camera pixels.
    float2 uv = (floor(i.texcoord * _MainTex_TexelSize.zw) + .5) * _MainTex_TexelSize.xy;
    float2 dx = float2(i.texel.x * 2, 0);
    float2 dy = float2(0, i.texel.y * 2);
    half4 left = SampleSpriteTexture(uv - dx);
    half4 right = SampleSpriteTexture(uv + dx);
    half4 up = SampleSpriteTexture(uv + dy);
    half4 down = SampleSpriteTexture(uv - dy);
    const half3 grey = half3(.26, .57, .17);
    half luma = dot(albedo, grey);
    half2 slope = half2(dot(left.rgb * left.a - right.rgb * right.a, grey),
                        dot(down.rgb * down.a - up.rgb * up.a, grey));
    half2 silhouette = half2(left.a - right.a, down.a - up.a);
    half2 incident = normalize(float2(-d.x, max(50, d.y * .55)));
    half facing = saturate(dot(slope * .72 + silhouette * .85, incident));
    half relief = (.78 + .30 * saturate(.5 + dot(slope, incident))) * intensity;

    // Cool, legible shadow colours. The overhead strip warms the upper values
    // towards lilac and catches the ridges of hair, shoulders and metal.
    half3 ambient = lerp(albedo, luma * half3(.80, .85, 1.15), .14) * half3(.65, .66, .80);
    half3 result = ambient + albedo * half3(.46, .34, .39) * relief;
    result += intensity * half3(.088, .041, .112) * smoothstep(.05, .43, luma);
    result += facing * intensity * half3(.34, .20, .43) * lerp(.34, 1, smoothstep(.02, .28, luma));

    // Hair highlights receive room lighting just like the rest of the costume.
    if (_IsHero > .5)
        return lerp(saturate(result), albedo, HeroBladeEmission(i.texcoord * _MainTex_TexelSize.zw, albedo));

    // Only enemies carry cyan and pink emissive inlays.
    half2 neon = ActorNeon(albedo);
    half core = smoothstep(.89, .99, min(albedo.r, min(albedo.g, albedo.b)));
    half3 lit = lerp(saturate(result), albedo, core);
    lit = lerp(lit, lerp(albedo, half3(.36, 1, 1), .63), neon.x);
    return lerp(lit, lerp(albedo, half3(1, .30, .86), .50), neon.y);
}
#endif
