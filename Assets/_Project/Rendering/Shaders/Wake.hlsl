#ifndef GAME_WAKE_INCLUDED
#define GAME_WAKE_INCLUDED

// The white water of the dogs' ship, for any sea she sails (0-1): round the hull, the two arms of the bow wave, the
// churned track astern. at: from her middle, x across and z towards her stern, she being 3.6 wide in the hold; way: how
// much way she has on (0-1); lace: the sea's own noise (0-1), which breaks the foam up; fade: 1, or less for a longer track.
float Wake(float2 at, float way, float lace, float fade)
{
    float x = abs(at.x), z = at.y, behind = z + 4.3;
    float beam = 3.35 - 1.15 * (1.0 - smoothstep(-4.4, -1.5, z)) - 1.3 * smoothstep(2.6, 4.8, z);
    float side = max(max(x - beam, -4.35 - z), z - 4.75);
    float foam = 1.0 - smoothstep(0.12 * way, lerp(0.16, 0.5, way) + 0.3 * lace * lerp(0.5, 1.0, way), side);
    if (behind > -0.4)
    {
        float arm = (x - 2.5 - behind * 0.36) / (0.24 + behind * 0.05);
        foam = max(foam, way * exp(-arm * arm * 1.4) * exp(-behind * 0.075 * fade)
                       * smoothstep(0.44, 0.6, lace + 0.12 * exp(-behind * 0.2)));
    }
    if (z > 4.3)
        foam = max(foam, way * (1.0 - smoothstep(1.2, 2.6 + 0.05 * z, x)) * exp(-(z - 4.3) * 0.07 * fade) * smoothstep(0.36, 0.66, lace));
    return foam;
}

#endif
