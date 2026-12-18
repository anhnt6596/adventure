#ifndef BATTLE_LIT_INCLUDED
#define BATTLE_LIT_INCLUDED

// The one lighting model of everything lit in battle: URP Lit's own (UniversalFragmentPBR, a non-metal of low
// smoothness), so it shades exactly as Unity's Lit shader does, the main light's real shadow map included. The
// ambient is a sky/ground hemisphere, then the distance fog and the fog over the map's border. Colours and
// intensities are set by DayNightLighting.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Assets/Framework/World/Runtime/Shaders/MapEdgeFog.hlsl"

// Linear, with the intensity already in.
float4 _BattleSkyColor;
float4 _BattleGroundColor;

// The shadow-casting light, set by URP while it renders the shadow map.
float3 _LightDirection;
float3 _LightPosition;

static const float BattleBayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

static const half BattleSmoothness = 0.2;

half3 BattleShade(half3 albedo, half3 normalWS, float3 positionWS)
{
    InputData input = (InputData)0;
    input.positionWS = positionWS;
    input.normalWS = normalWS;
    input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(positionWS);
    input.shadowCoord = TransformWorldToShadowCoord(positionWS);
    input.bakedGI = lerp(_BattleGroundColor.rgb, _BattleSkyColor.rgb, normalWS.y * 0.5 + 0.5);
    input.shadowMask = half4(1, 1, 1, 1);

    SurfaceData surface = (SurfaceData)0;
    surface.albedo = albedo;
    surface.smoothness = BattleSmoothness;
    surface.occlusion = 1;
    surface.alpha = 1;
    return UniversalFragmentPBR(input, surface).rgb;
}

half3 BattleFog(half3 color, float3 positionWS)
{
    color = MixFog(color, InitializeInputDataFog(float4(positionWS, 1.0), 0.0));
    return lerp(color, unity_FogColor.rgb, MapEdgeFog(positionWS));
}

// Below 1 dissolves the surface in an ordered dither: still opaque, so overlapping parts never sort against each
// other the way a blended fade would, and the shadow it casts dissolves with it.
void BattleDither(float4 positionCS, half fade)
{
    uint2 cell = uint2(positionCS.xy) % 4;
    clip(fade - (BattleBayer[cell.y * 4 + cell.x] + 0.5) / 16.0);
}

float4 BattleShadowPositionCS(float3 positionOS, float3 normalOS)
{
    float3 positionWS = TransformObjectToWorld(positionOS);
    float3 normalWS = TransformObjectToWorldNormal(normalOS);
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
#else
    float3 lightDirectionWS = _LightDirection;
#endif
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS)));
}

#endif
