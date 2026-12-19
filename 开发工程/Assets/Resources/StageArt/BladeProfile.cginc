#ifndef UTM_BLADE_PROFILE
#define UTM_BLADE_PROFILE
float4 _BladeLine;
half _IsHero;
float4 _OverheadHair;

// Only sample the painted blade within this pose. Never generate coverage or
// recolour a blade texel. On overhead swings the fringe is just below the blade.
half HeroBladeEmission(float2 uvPx, half3 source)
{
    float2 px = floor(uvPx) + .5;
    if (_BladeLine.x == 0 || (px.x >= _OverheadHair.x && px.y < _OverheadHair.y)) return 0;
    float2 axis = _BladeLine.zw - _BladeLine.xy;
    float2 delta = px - _BladeLine.xy;
    float t = saturate(dot(delta, axis) / max(1, dot(axis, axis)));
    float2 offset = delta - t * axis;
    bool paint = (source.b > .46 && source.g > .33 && source.b - source.r > .18)
              || min(source.g, source.b) > .82;
    return paint && dot(offset, offset) <= 81 ? 1 : 0;
}
#endif
