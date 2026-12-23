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

// The shadows of clouds passing over, for the camera whose light sets them (DayLightConfig): x how dark, 0 for none;
// y the share of the sky's places that hold a cloud; zw how far they have drifted.
float4 _CloudShade;

half3 GameCloudShade(half3 color, float3 positionWS)
{
#ifndef GAME_NO_CLOUD_SHADE
    if (_CloudShade.x > 0.0)
    {
        // One place to each square of the ground; a cloud is four rounds run together, well inside its square: many are
        // middling, a few huge.
        float2 at = (positionWS.xz - _CloudShade.zw) / 170.0;
        at.x += floor(at.y) * 0.37;
        float2 place = floor(at), from = frac(at) - 0.5;
        float roll = frac(sin(dot(place, float2(127.1, 311.7))) * 43758.5453), turn = frac(roll * 57.0);
        if (roll < _CloudShade.y)
        {
            from += float2(0.16, 0.5) * (float2(turn, frac(roll * 131.0)) - 0.5);
            from /= lerp(0.35, 1.0, turn * turn);
            float2 a = from * float2(1.0, 1.25), b = a - float2(0.19, 0.1 * turn), c = a + float2(0.18, 0.12 * turn - 0.03),
                   d = a - float2(0.12 * turn - 0.04, -0.13);
            float cloud = saturate(1.0 - dot(a, a) / 0.055) + saturate(1.0 - dot(b, b) / 0.03) + saturate(1.0 - dot(c, c) / 0.04) +
                          saturate(1.0 - dot(d, d) / 0.045);
            color *= 1.0 - smoothstep(0.05, 0.6, cloud) * _CloudShade.x * half3(1.1, 1.0, 0.85);
        }
    }
#endif
    return color;
}

// The corners of flat faces come joined (FlatMesh.cs, which packs them): one vertex for a block's three faces, its normal
// holding all of theirs and longer than 2; any other normal has length 1. The pixel then finds the face's own normal
// from the slope of its position. In world space: xyz the normal's direction, w 1 at a joined corner.
half4 GameVertexNormal(float3 normalOS)
{
    return half4(TransformObjectToWorldNormal(normalOS), dot(normalOS, normalOS) > 2.25 ? 1.0 : 0.0);
}

// fromCamera: the position less the camera's, subtracted in the vertex shader: the UI's studios and the lobby stand so far
// from the origin that the position itself is too coarse to take a slope from. Call it before any clip.
half3 GameNormal(half4 normalWS, float3 fromCamera)
{
    float3 face = cross(ddy(fromCamera), ddx(fromCamera));
    face *= dot(face, normalWS.xyz) < 0.0 ? -1.0 : 1.0;   // a joined normal is always on its faces' outer side
    return normalWS.w > 0.001 ? half3(SafeNormalize(face)) : normalize(normalWS.xyz);
}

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
    return GameCloudShade(UniversalFragmentPBR(input, surface).rgb, positionWS);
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

static const float3 GameJoinFrom = float3(0.3713907, 0.5570860, 0.7427814);   // FlatMesh.From

// How far the shadow's normal bias moves a joined corner: each face the light reaches by as much as ApplyShadowBias would
// move it alone. A face turned from the light is left out, or the corner would draw the shadow's outline inward; one
// just turning away fades out.
float3 GameShadowInset(float3 normalOS, float3 lightDirectionWS)
{
    float size = length(normalOS);
    int faces = size < 3.5 ? 3 : 2;
    float3 way = normalOS / size, across = normalize(cross(way, GameJoinFrom)), along = cross(way, across);
    float turn = (size - (faces == 3 ? 2.0 : 4.0)) / faces, upright = sqrt(1.0 / faces), lean = sqrt(1.0 - 1.0 / faces);
    float3 inset = 0.0;
    for (int i = 0; i < faces; i++)
    {
        float angle = (turn + (float)i / faces) * TWO_PI;
        float3 normalWS = TransformObjectToWorldNormal(way * upright + (across * cos(angle) + along * sin(angle)) * lean);
        float lit = saturate(dot(normalWS, lightDirectionWS));
        inset += normalWS * ((1.0 - lit) * saturate(lit * 10.0));
    }
    return inset;
}

float4 GameShadowPositionCS(float3 positionOS, float3 normalOS)
{
    float3 positionWS = TransformObjectToWorld(positionOS);
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
#else
    float3 lightDirectionWS = _LightDirection;
#endif
    if (dot(normalOS, normalOS) > 2.25)
        positionWS += lightDirectionWS * _ShadowBias.x + GameShadowInset(normalOS, lightDirectionWS) * _ShadowBias.y;
    else
        positionWS = ApplyShadowBias(positionWS, TransformObjectToWorldNormal(normalOS), lightDirectionWS);
    return ApplyShadowClamping(TransformWorldToHClip(positionWS));
}

#endif
