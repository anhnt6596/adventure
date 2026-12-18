#ifndef GAME_LIT_INCLUDED
#define GAME_LIT_INCLUDED

// The game's one lighting model: URP Lit's own (UniversalFragmentPBR), so a surface shades exactly as on Unity's Lit
// shader: the main and additional lights with their shadow maps, the environment ambient of the Lighting window
// (RenderSettings), reflections, and Unity's fog.

// Matte, as the mockups' Lambert materials are: URP Lit's own switches turn off the specular highlight and the
// reflection of the sky (which greyed the colours, most on faces seen at a slant, as the battle camera sees them).
// The diffuse light, the ambient, the shadows and the fog are URP Lit's as before.
#define _SPECULARHIGHLIGHTS_OFF
#define _ENVIRONMENTREFLECTIONS_OFF

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Assets/Framework/World/Runtime/Shaders/MapEdgeFog.hlsl"

// Colour numbers are authored as the mockups render them (three.js, Docs/ui-mockups): the numbers are the linear
// albedo itself. A vertex colour reaches the shader as authored and is used as it is. A material Color arrives
// converted from sRGB to linear by Unity, so it is turned back to its authored numbers here.
half3 GameAuthoredColor(half3 materialColor)
{
#ifdef UNITY_COLORSPACE_GAMMA
    return materialColor;
#else
    return LinearToSRGB(materialColor);
#endif
}

// For a shader with no smoothness or metallic of its own.
#define GAME_DEFAULT_SMOOTHNESS 0.2
#define GAME_DEFAULT_METALLIC 0.0

// Set by URP while it renders a shadow map.
float3 _LightDirection;
float3 _LightPosition;

static const float GameBayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

// positionCS: the fragment's SV_POSITION.
half3 GameShade(half3 albedo, half3 normalWS, float3 positionWS, float4 positionCS, half smoothness, half metallic)
{
    InputData input = (InputData)0;
    input.positionWS = positionWS;
    input.positionCS = positionCS;
    input.normalWS = normalWS;
    input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(positionWS);
    input.shadowCoord = TransformWorldToShadowCoord(positionWS);
    input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    input.bakedGI = SampleSH(normalWS);
    input.shadowMask = half4(1, 1, 1, 1);

    SurfaceData surface = (SurfaceData)0;
    surface.albedo = albedo;
    surface.metallic = metallic;
    surface.smoothness = smoothness;
    surface.occlusion = 1;
    surface.alpha = 1;
    return UniversalFragmentPBR(input, surface).rgb;
}

// 0: URP's linear fog as it is; 1: the linear fog's amount squared, clearer near and as thick far (set globally; the
// Gallery's cat island uses it, as its mockup does).
float _GameFogCurve;

// The distance fog, then the fog over the map's border (MapEdgeFog.hlsl; none when no map has set it).
half3 GameFog(half3 color, float3 positionWS)
{
    half visible = ComputeFogFactor(TransformWorldToHClip(positionWS).z);
#if defined(FOG_LINEAR_KEYWORD_DECLARED)
    if (FOG_LINEAR)
    {
        half amount = 1.0h - visible;
        visible = lerp(visible, 1.0h - amount * amount, (half)_GameFogCurve);
    }
#endif
    color = MixFog(color, visible);
    return lerp(color, unity_FogColor.rgb, MapEdgeFog(positionWS));
}

// Below 1 dissolves the surface in an ordered dither: still opaque, so overlapping parts never sort against each
// other the way a blended fade would, and the shadow it casts dissolves with it.
void GameDither(float4 positionCS, half fade)
{
    uint2 cell = uint2(positionCS.xy) % 4;
    clip(fade - (GameBayer[cell.y * 4 + cell.x] + 0.5) / 16.0);
}

float4 GameShadowPositionCS(float3 positionOS, float3 normalOS)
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
