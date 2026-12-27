// Cloth with a picture (the ship's flag and sails, the Picture faces of their sheets), lit as URP Lit
// (GameLit.hlsl) like every other surface: _BaseMap laid over the sheet's own colour, _BaseColor, which shows
// wherever the picture is clear. _Flash whitens a figure that is hit, as Figure.shader; _Fade dithers it away, its shadow with it.
Shader "Game/Cloth"
{
    Properties
    {
        _BaseMap ("Picture", 2D) = "white" {}
        _BaseColor ("Sheet colour", Color) = (1, 1, 1, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.2
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Flash ("Flash", Range(0, 1)) = 0
        _Hit ("Just hit", Range(0, 1)) = 0
        _FlashColor ("Flash colour", Color) = (1, 1, 1, 1)
        _Fade ("Fade", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "GameLit.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Smoothness;
            half _Metallic;
            half _Flash;
            half _Hit;
            half4 _FlashColor;
            half _Fade;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // The shared passes' colour, for the shadow and depth passes only: the lit pass reads the picture per pixel.
        half3 Albedo(Attributes input) { return GameAuthoredColor(_BaseColor.rgb); }

        #define GAME_SMOOTHNESS _Smoothness
        #define GAME_METALLIC _Metallic
        #include "GameLitPasses.hlsl"

        struct ClothVaryings
        {
            float4 positionCS : SV_POSITION;
            float3 fromCamera : TEXCOORD0;
            half4 normalWS : TEXCOORD1;
            float2 uv : TEXCOORD2;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        ClothVaryings ClothVert(Attributes input)
        {
            ClothVaryings output;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(positionWS);
            output.fromCamera = positionWS - GetCameraPositionWS();
            output.normalWS = GameVertexNormal(input.normalOS);
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            return output;
        }

        half4 ClothFrag(ClothVaryings input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            half3 normalWS = GameNormal(input.normalWS, input.fromCamera);
            float3 positionWS = input.fromCamera + GetCameraPositionWS();
            GameDither(input.positionCS, _Fade);
            half4 picture = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
            half3 albedo = lerp(GameAuthoredColor(_BaseColor.rgb), picture.rgb, picture.a);
            albedo = lerp(albedo, GameAuthoredColor(_FlashColor.rgb), _Flash);
            half3 color = GameShade(albedo, normalWS, positionWS, input.positionCS, _Smoothness, _Metallic);
            return half4(lerp(GameFog(color, positionWS), half3(1, 1, 1), _Hit), 1.0);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex ClothVert
            #pragma fragment ClothFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            // URP reads this (not the renderer's Receive Shadows) to leave shadows off a material; multi_compile, as only
            // materials made at run time turn it on.
            #pragma multi_compile_local_fragment _ _RECEIVE_SHADOWS_OFF
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment DepthFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
}
