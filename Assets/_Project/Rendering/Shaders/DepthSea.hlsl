#ifndef DEPTH_SEA_INCLUDED
#define DEPTH_SEA_INCLUDED

// The sea drawn from its depth picture alone (DepthSea.cs), as Docs/ui-mockups/sea-depth.js draws it: what its water
// (SeaWater.shader) and its floor (SeaFloor.shader) share. The numbers are the mockup's: keep them in step.
// Both are one flat square round the camera; places are in the sea's own frame, x and z, its surface at y 0.

#include "GameLit.hlsl"

TEXTURE2D(_DepthTex);
SAMPLER(sampler_DepthTex);

CBUFFER_START(UnityPerMaterial)
    float4 _Area;      // of the depths: x0, z0, size x, size z
    float4 _Place;     // a place's own spot in the depths: turned by (cos, sin), then moved by (z, w)
    float4 _Bed;       // how deep the open sea lies; how much its floor rises and falls, 0 flat; the lowest it gets; how fast it sinks away far out
    float4 _Move;      // seconds; how far the sea has run by toward +z; 1 when the depths count, 0 open sea all over; how far off the depths' middle the floor starts to sink away
    float _Murk;       // how fast the floor is lost in the water on the way down: 1, less is clearer
    float _Rock;       // how far bare rock shows on the floor's steep faces, 0 none
    float3 _Blocks;    // SEA_BLOCKS: how wide the floor's squares are; (z) their heights are whole steps of this, 0 steps of 0.8; how far in from the picture's edge it fades out, 0: the squares go on without end
    half4 _Earth;      // SEA_BLOCKS: the island's own earth, on the sides of the squares near the surface
    half4 _Shallow;
    half4 _Mid;
    half4 _Deep;
    half4 _Light;      // what falls on the water; a: the sun or moon caught on its ripples
    half4 _DeepTint;   // a: light playing on the floor
    half4 _Foam;       // a: how well the floor shows through the water
    float4 _SunSide;   // toward the sun, x and z
    float4 _Hit;       // a shot fallen: x, z, seconds since, below 0 none; 1: a ship lies at 0, 0, with foam round her
CBUFFER_END

#define SEA_ROCKS 4
float4 _Rocks[SEA_ROCKS];   // x, z, how wide: foam round each; SEA_BLOCKS: and the floor climbs to just under the surface there

// SEA_BLOCKS: how the open floor lies, worked out once (DepthSea.cs): a point a square, 256 by 256 and round again. r: bank or hollow; g: how rough.
TEXTURE2D(_LiesTex);

float _SeaPlain;   // 1: low graphics (GraphicsQuality): plain blue water that nothing is seen through, and no floor

struct SeaAttributes
{
    float4 positionOS : POSITION;
};

struct SeaVaryings
{
    float4 positionCS : SV_POSITION;
    float2 at : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
};

float3 SeaEye() { return TransformWorldToObject(GetCameraPositionWS()); }

SeaVaryings SeaVert(SeaAttributes input)
{
    SeaVaryings output;
    float3 p = input.positionOS.xyz;
    p.xz += SeaEye().xz;
    output.at = p.xz;
    output.positionWS = TransformObjectToWorld(p);
    output.positionCS = TransformWorldToHClip(output.positionWS);
    return output;
}

float SeaFbm(float2 p)
{
    return SeaNoise(p).r * 0.6 + SeaNoise(float2(0.8 * p.x - 0.6 * p.y, 0.6 * p.x + 0.8 * p.y) * 2.1 + 9.7).g * 0.28 + SeaNoise(p * 4.3 + 3.1).b * 0.12;
}

// Patterns go with the water when it runs past a ship that stands still.
float2 OnSea(float2 p) { return float2(p.x, p.y - _Move.y); }

// A spot of the sea, and a place now over one, in the depths. The sea and the land keep one grid: quarter turns, whole squares.
float2 Laid(float2 s) { return float2(s.x * _Place.x - s.y * _Place.y, s.x * _Place.y + s.y * _Place.x) + _Place.zw; }
float2 InDepths(float2 p) { return Laid(OnSea(p)); }

// Banks out at sea: mostly deep, one here and there, never close under the surface.
float SeaBanks(float2 s, float d)
{
    if (_Bed.y <= 0.0) return d;
    float hill = 0.22 + 0.78 * smoothstep(0.14, 0.64, SeaNoise(s * 0.075 + 5.3).r * 0.7 + SeaNoise(s * 0.19 + 2.1).g * 0.3);
    return d + _Bed.y * smoothstep(_Bed.x * 0.7, _Bed.x, d) * (hill - 0.38);
}

#if defined(SEA_BLOCKS)
// The floor in squares, each at one height, a point of the picture each. They go with the sea, and so does the land.
static bool _ByRock;   // whether any of the Rocks is near enough to this line of sight to look at: seldom

// The height of a whole square: that of its middle, in steps; 0 on land whose own walls stop at the water.
float SquareAt(float2 cell)
{
    float2 s = (cell + 0.5) * _Blocks.x, uv = (Laid(s) - _Area.xy) / _Area.zw;
    float d = _Bed.x;
    if (_Move.z > 0.5 && all(uv == saturate(uv))) d = min(d, SAMPLE_TEXTURE2D_LOD(_DepthTex, sampler_DepthTex, uv, 0).r * 6.0);
    if (_Bed.y > 0.0)
    {
        float2 lie = LOAD_TEXTURE2D(_LiesTex, int2(cell) & 255).rg;
        d += _Bed.y * smoothstep(_Bed.x * 0.7, _Bed.x, d) * (lie.r - 0.38);
        if (_ByRock)
            for (int i = 0; i < SEA_ROCKS; i++)
                if (_Rocks[i].z > 0.0) d = min(d, 0.5 + max(0.0, length(s - OnSea(_Rocks[i].xy)) - _Rocks[i].z) * (0.35 + 0.75 * lie.g));
    }
    if (d < 0.2) return 0.0;
    return _Blocks.z > 0.0 ? max(1.0, floor(d / _Blocks.z + 0.5)) * _Blocks.z : floor(d / 0.8) * 0.8 + 0.4;
}
#endif

// How deep the floor lies, in units.
float BedAt(float2 p)
{
    float2 uv = (InDepths(p) - _Area.xy) / _Area.zw;
    float d = _Bed.x;
    if (_Move.z > 0.5 && all(uv == saturate(uv))) d = min(d, SAMPLE_TEXTURE2D_LOD(_DepthTex, sampler_DepthTex, uv, 0).r * 6.0);
    return SeaBanks(OnSea(p), d);
}

#define SEA_REACH 16.0

// How far out from the nearest land, in units.
float OutAt(float2 p)
{
    float2 uv = (InDepths(p) - _Area.xy) / _Area.zw;
    if (_Move.z < 0.5 || any(uv != saturate(uv))) return SEA_REACH;
    float e = SAMPLE_TEXTURE2D_LOD(_DepthTex, sampler_DepthTex, uv, 0).g * SEA_REACH;
    #if defined(SEA_BLOCKS)
    e = max(0.0, e - 1.0);   // kept one more, for the edge itself to come out right between two points
    #endif
    return e;
}

// How deep it looks: true in the shallows, then falling away faster than it is built, with banks and holes far out.
float SeaLooks(float2 p, float d)
{
    float out_ = max(0.0, length(InDepths(p) - _Area.xy - _Area.zw * 0.5) - _Move.w), k = max(0.0, d - 1.0);
    float looks = d + 0.8 * k * k;
    if (_Bed.y <= 0.0) looks *= lerp(1.0, 0.45 + 1.3 * SeaFbm(OnSea(p) * 0.05 + 5.3), smoothstep(2.6, _Bed.x, d));
    return looks + _Bed.w * min(out_, 60.0);
}

// How deep the open sea looks there, whatever its floor does.
float SeaOpenLooks(float2 p)
{
    float out_ = max(0.0, length(InDepths(p) - _Area.xy - _Area.zw * 0.5) - _Move.w), k = max(0.0, _Bed.x - 1.0);
    return _Bed.x + 0.8 * k * k + _Bed.w * min(out_, 60.0);
}

// The water's own colour by depth, from the island's three.
float3 SeaColour(float d)
{
    float3 col = lerp(lerp(_Shallow.rgb, 1.0, 0.3), _Shallow.rgb, smoothstep(0.1, 1.5, d));
    col = lerp(col, lerp(_Shallow.rgb, _Mid.rgb, 0.55), smoothstep(1.2, 5.0, d));
    col = lerp(col, _Mid.rgb, smoothstep(4.0, 12.0, d));
    col = lerp(col, lerp(_Mid.rgb, _Deep.rgb, 0.5), smoothstep(10.0, 25.0, d));
    col = lerp(col, _Deep.rgb, smoothstep(22.0, 48.0, d));
    return lerp(col, _Deep.rgb * 0.65, smoothstep(45.0, 90.0, d)) * lerp(1.0, _DeepTint.rgb, smoothstep(2.0, 14.0, d));
}

#endif
