#ifndef GAME_LIT_PASSES_INCLUDED
#define GAME_LIT_PASSES_INCLUDED

// The passes of a solid, dither-fading GameLit shader. The shader includes this after its Attributes (position,
// normal), its UnityPerMaterial buffer (holding _Fade) and its Albedo(Attributes). It may define GAME_SMOOTHNESS and
// GAME_METALLIC to its own properties first.

#ifndef GAME_SMOOTHNESS
#define GAME_SMOOTHNESS GAME_DEFAULT_SMOOTHNESS
#endif
#ifndef GAME_METALLIC
#define GAME_METALLIC GAME_DEFAULT_METALLIC
#endif

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    half3 normalWS : TEXCOORD1;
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
    output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(output.positionWS);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.albedo = Albedo(input);
    return output;
}

half4 LitFrag(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    GameDither(input.positionCS, _Fade);
    half3 color = GameShade(input.albedo, normalize(input.normalWS), input.positionWS, input.positionCS,
        GAME_SMOOTHNESS, GAME_METALLIC);
    return half4(GameFog(color, input.positionWS), 1.0);
}

struct DepthVaryings
{
    float4 positionCS : SV_POSITION;
    half3 normalWS : TEXCOORD0;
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
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    return output;
}

half4 DepthFrag(DepthVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    GameDither(input.positionCS, _Fade);
    return input.positionCS.z;
}

half4 DepthNormalsFrag(DepthVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    GameDither(input.positionCS, _Fade);
#if defined(_GBUFFER_NORMALS_OCT)
    float3 normalWS = normalize(input.normalWS);
    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
    return half4(PackFloat2To888(remappedOctNormalWS), 0.0);
#else
    return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
#endif
}

#endif
