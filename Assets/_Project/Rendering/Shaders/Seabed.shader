// The seabed: Game/Figure's lighting on its vertex colours, plus light rippling over it where it lies shallow
// (caustics), as the mockup's seabed (cat-island.html, caustic()): the same pattern, colour, strength and fade with
// depth. The pattern runs in the mesh's own x/z, its depth is _WaterY less the vertex's own height, so it matches the
// mockup's numbers as long as the seabed mesh is built in the island's units (it is).
Shader "Game/Seabed"
{
    Properties
    {
        _Smoothness ("Smoothness", Range(0, 1)) = 0.2
        _Metallic ("Metallic", Range(0, 1)) = 0
        _SideColor ("Side colour", Color) = (1, 1, 1, 1)
        _Flash ("Flash", Range(0, 1)) = 0
        _Fade ("Fade", Range(0, 1)) = 1
        _WaterY ("Water level (object space)", Float) = 0
        _Caustics ("Caustics strength", Range(0, 1)) = 0.3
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
            half _Fade;
            float _WaterY;
            half _Caustics;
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
            return lerp(color, half3(1, 1, 1), _Flash);
        }

        #define GAME_SMOOTHNESS _Smoothness
        #define GAME_METALLIC _Metallic
        #include "GameLitPasses.hlsl"

        // The mockup's caustic(): two crossing wavy sine bands, bright where they cross zero.
        half Caustic(float2 p, float t)
        {
            float v = sin(p.x * 1.3 + t * 1.1 + sin(p.y * 1.7 + t)) + sin(p.y * 1.1 - t * 0.9 + sin(p.x * 1.5 - t * 0.7));
            float w = sin((p.x + p.y) * 0.9 + t * 0.8 + sin(p.x * 0.7 - t * 0.6));
            return pow(1.0 - saturate(abs(v) * 0.5), 6.0) + 0.5 * pow(1.0 - saturate(abs(w)), 8.0);
        }

        struct BedVaryings
        {
            float4 positionCS : SV_POSITION;
            float3 fromCamera : TEXCOORD0;
            half4 normalWS : TEXCOORD1;
            half3 albedo : TEXCOORD2;
            float3 bed : TEXCOORD3;   // object x, z and depth under the water
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        BedVaryings BedVert(Attributes input)
        {
            BedVaryings output;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(positionWS);
            output.fromCamera = positionWS - GetCameraPositionWS();
            output.normalWS = GameVertexNormal(input.normalOS);
            output.albedo = Albedo(input);
            output.bed = float3(input.positionOS.x, input.positionOS.z, _WaterY - input.positionOS.y);
            return output;
        }

        half4 BedFrag(BedVaryings input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            half3 normalWS = GameNormal(input.normalWS, input.fromCamera);
            float3 positionWS = input.fromCamera + GetCameraPositionWS();
            half3 color = GameShade(input.albedo, normalWS, positionWS, input.positionCS,
                GAME_SMOOTHNESS, GAME_METALLIC);
            half fade = 1.0 - smoothstep(0.3, 3.0, input.bed.z);
            color += half3(0.85, 1.0, 0.95) * (Caustic(input.bed.xy * 0.9, _Time.y) * _Caustics * fade);
            return half4(GameFog(color, positionWS), 1.0);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex BedVert
            #pragma fragment BedFrag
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
