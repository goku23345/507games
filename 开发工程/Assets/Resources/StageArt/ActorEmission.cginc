#ifndef UTM_ACTOR_EMISSION
#define UTM_ACTOR_EMISSION
// Sample the original palette, before room light, so lilac highlights and white
// hit flashes cannot turn into new emitters. X = cyan, Y = hot pink.
half2 ActorNeon(half3 c)
{
    half teal = smoothstep(.38, .72, min(c.g, c.b)) *
                smoothstep(.08, .25, min(c.g, c.b) - c.r) *
                (1 - smoothstep(.17, .34, abs(c.g - c.b)));
    half pink = smoothstep(.53, .76, min(c.r, c.b)) *
                smoothstep(.30, .56, min(c.r, c.b) - c.g);
    return half2(teal, pink);
}
#endif
