#ifndef GAME_LIT_PASSES_INCLUDED
#define GAME_LIT_PASSES_INCLUDED

// The passes of a solid, dither-fading GameLit shader. The shader includes this after its Attributes (position,
// normal), its UnityPerMaterial buffer (holding _Fade) and its Albedo(Attributes). It may define GAME_SMOOTHNESS and
// GAME_METALLIC to its own properties first, and GAME_SURFACE(albedo, positionWS) to change the colour at each pixel,
// and GAME_HIT to how white a blow still leaves it: over its light and shade, or a pale one, or one at night, would not show it.

#ifndef GAME_SMOOTHNESS
#define GAME_SMOOTHNESS GAME_DEFAULT_SMOOTHNESS
#endif
#ifndef GAME_METALLIC
#define GAME_METALLIC GAME_DEFAULT_METALLIC
#endif

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 fromCamera : TEXCOORD0;
    half4 normalWS : TEXCOORD1;   // GameVertexNormal
    half3 albedo : TEXCOORD2;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings LitVert(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(positionWS);
    output.fromCamera = positionWS - GetCameraPositionWS();
    output.normalWS = GameVertexNormal(input.normalOS);
    output.albedo = Albedo(input);
    return output;
}

half4 LitFrag(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    half3 normalWS = GameNormal(input.normalWS, input.fromCamera);
    float3 positionWS = input.fromCamera + GetCameraPositionWS();
    GameDither(input.positionCS, _Fade);
    half3 albedo = input.albedo;
#ifdef GAME_SURFACE
    albedo = GAME_SURFACE(albedo, positionWS);
#endif
    half3 color = GameShade(albedo, normalWS, positionWS, input.positionCS,
        GAME_SMOOTHNESS, GAME_METALLIC);
    color = GameFog(color, positionWS);
#ifdef GAME_HIT
    color = lerp(color, half3(1, 1, 1), GAME_HIT);
#endif
    return half4(color, 1.0);
}

struct DepthVaryings
{
    float4 positionCS : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

DepthVaryings ShadowVert(Attributes input)
{
    DepthVaryings output = (DepthVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    output.positionCS = GameShadowPositionCS(input.positionOS.xyz, input.normalOS);
    return output;
}

DepthVaryings DepthVert(Attributes input)
{
    DepthVaryings output = (DepthVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
    return output;
}

half4 DepthFrag(DepthVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    GameDither(input.positionCS, _Fade);
    return input.positionCS.z;
}

struct DepthNormalsVaryings
{
    float4 positionCS : SV_POSITION;
    float3 fromCamera : TEXCOORD0;
    half4 normalWS : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

DepthNormalsVaryings DepthNormalsVert(Attributes input)
{
    DepthNormalsVaryings output = (DepthNormalsVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(positionWS);
    output.fromCamera = positionWS - GetCameraPositionWS();
    output.normalWS = GameVertexNormal(input.normalOS);
    return output;
}

half4 DepthNormalsFrag(DepthNormalsVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    float3 normalWS = GameNormal(input.normalWS, input.fromCamera);
    GameDither(input.positionCS, _Fade);
#if defined(_GBUFFER_NORMALS_OCT)
    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
    return half4(PackFloat2To888(remappedOctNormalWS), 0.0);
#else
    return half4(normalWS, 0.0);
#endif
}

#endif
