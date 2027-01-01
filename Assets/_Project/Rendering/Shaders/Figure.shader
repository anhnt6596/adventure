// Blender figures, lit as URP Lit (GameLit.hlsl). The colour comes from the vertex colour, so a whole figure is one
// mesh with one material. A vertex whose colour alpha is 0 takes _SideColor instead, the dog or cat colour, shaded
// by its rgb (white for the plain side colour, grey for a darker band), so one model serves both sides. Vertex
// colours are the mockups' numbers, used as linear albedo (GameAuthoredColor). _Flash whitens the figure when it is
// hit; _Fade dithers it away, its shadow with it.
Shader "Game/Figure"
{
    Properties
    {
        _Smoothness ("Smoothness", Range(0, 1)) = 0.2
        _Metallic ("Metallic", Range(0, 1)) = 0
        _SideColor ("Side colour", Color) = (1, 1, 1, 1)
        _Flash ("Flash", Range(0, 1)) = 0
        _Hit ("Just hit", Range(0, 1)) = 0
        _FlashColor ("Flash colour", Color) = (1, 1, 1, 1)
        _Fade ("Fade", Range(0, 1)) = 1
        _Natural ("Land, uneven in tone: the mockup's units to one of the world's; 0 for none", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "GameLit.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half _Smoothness;
            half _Metallic;
            half4 _SideColor;
            half _Flash;
            half _Hit;
            half4 _FlashColor;
            half _Fade;
            float _Natural;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        half3 Albedo(Attributes input)
        {
            half3 own = input.color.rgb;
            half3 color = lerp(GameAuthoredColor(_SideColor.rgb) * own, own, step(0.5, input.color.a));
            return lerp(color, GameAuthoredColor(_FlashColor.rgb), _Flash);
        }

        half3 Land(half3 albedo, float3 positionWS, half3 normalWS)
        {
            if (_Natural > 0.0) albedo = GameNatural(albedo, positionWS * _Natural, normalWS);
            return albedo;
        }

        #define GAME_SMOOTHNESS _Smoothness
        #define GAME_METALLIC _Metallic
        #define GAME_HIT _Hit
        #define GAME_SURFACE(albedo, positionWS) Land(albedo, positionWS, normalWS)
        #include "GameLitPasses.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex LitVert
            #pragma fragment LitFrag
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
