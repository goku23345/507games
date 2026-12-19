#ifndef UTM_LAMP_FIELD
#define UTM_LAMP_FIELD
// Top-left wall pixels, shared by the room, moving scenery and actor sprites.
float4 _Lamps[4], _Loss, _Room;
float _ArenaFill;

float2 RoomPixels(float2 world)
{
    return (world - _Room.xy) * float2(_Room.z, -_Room.z) + float2(0, _Room.w);
}

float2 FixtureOffset(float2 px, out float4 lamp, out float power)
{
    // The fixtures occupy separate bays. A broken lamp never borrows its neighbour's power.
    lamp = _Lamps[0];
    power = 1 - _Loss.x;
    [unroll] for (int n = 1; n < 4; n++)
    {
        if (_Lamps[n].z > 0 && abs(px.x - _Lamps[n].x) < abs(px.x - lamp.x))
        {
            lamp = _Lamps[n];
            power = 1 - _Loss[n];
        }
    }
    return px - lamp.xy;
}

float LampBeam(float2 d, float halfWidth)
{
    float width = min(210 + 100 * _ArenaFill, halfWidth + 38 + max(0, d.y) * (.39 + .13 * _ArenaFill));
    return (1 - smoothstep(.06, 1, abs(d.x) / width)) * smoothstep(-32, 12, d.y);
}

float LampPool(float beam, float down, float power)
{
    // The two powered strips also bounce light into the gaps between bays.
    float direct = beam * (1 - smoothstep(280, 665, down)) * power;
    return lerp(direct, 1, .19 * _ArenaFill);
}
#endif
