// Cloud, spray and gun smoke of the opening (OceanStage): lit by the sun and the sky with a glow of its own, see-through
// by _Opacity, coloured by vertex; _Fogged 0 keeps the sky's clouds out of the distance fog.
Shader "Game/Vapour"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _Glow ("Glow", Color) = (0, 0, 0, 1)
        _Opacity ("Opacity", Range(0, 1)) = 1
        _Fogged ("Fogged", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #define GAME_NO_CLOUD_SHADE
            #include "GameLit.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _Glow;
                half _Opacity;
                half _Fogged;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 fromCamera : TEXCOORD0;
                half4 normalWS : TEXCOORD1;
                half3 albedo : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.fromCamera = positionWS - GetCameraPositionWS();
                output.normalWS = GameVertexNormal(input.normalOS);
                output.albedo = _BaseColor.rgb * input.color.rgb;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normalWS = GameNormal(input.normalWS, input.fromCamera);
                float3 positionWS = input.fromCamera + GetCameraPositionWS();
                half3 color = GameShade(input.albedo, normalWS, positionWS, input.positionCS,
                                        GAME_DEFAULT_SMOOTHNESS, GAME_DEFAULT_METALLIC) + _Glow.rgb;
                return half4(lerp(color, GameFog(color, positionWS), _Fogged), _Opacity);
            }
            ENDHLSL
        }
    }
}
