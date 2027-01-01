// The sun's rays over the sea (DepthSea.cs): soft shafts, each falling on its own spot of the world and reaching up out of
// the picture toward the sun. They breathe slowly, never all at once, and fade when the eye is far off. As sea-depth.js.
Shader "Game/SunRays"
{
    Properties
    {
        [NoScaleOffset] _Shaft ("Shaft (a)", 2D) = "white" {}
        _Tone ("Colour; how strong", Vector) = (1, 1, 1, 0)
        _Sun ("Toward the sun; seconds", Vector) = (0, 1, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+400" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            // Lightens what is under it without ever burning out to white.
            Blend One OneMinusSrcColor, Zero One
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_Shaft);
            SAMPLER(sampler_Shaft);

            CBUFFER_START(UnityPerMaterial)
                half4 _Tone;
                float4 _Sun;
            CBUFFER_END
            float _SeaPlain;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 beam : TEXCOORD1;   // x, z, how wide, its rhythm
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float strength : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float t = _Sun.w + input.beam.w * 10.0, up = UNITY_MATRIX_P._m11 < 0.0 ? -1.0 : 1.0;   // -1: this picture is drawn upside down
                float4 foot = TransformWorldToHClip(TransformObjectToWorld(float3(input.beam.x, 0.0, input.beam.y)));
                float2 at = foot.xy / foot.w * float2(1.0, up);
                float side = clamp(mul((float3x3)UNITY_MATRIX_V, _Sun.xyz).x * 1.6, -1.0, 1.0);
                float y = lerp(-1.25, 1.15, input.uv.y);   // from over the top edge to under the bottom one: its end is never seen
                float wide = 1.7 * input.beam.z * UNITY_MATRIX_P._m00 / foot.w * lerp(1.15, 0.6, input.uv.y);
                float breath = smoothstep(-0.35, 0.9, sin(t * 0.23) + 0.25 * sin(t * 0.61));
                output.uv = input.uv;
                output.strength = breath * (1.0 - smoothstep(34.0, 52.0, foot.w)) * step(1.0, foot.w) * (1.0 - smoothstep(1.1, 1.6, abs(at.x)));
                output.positionCS = float4(at.x + side * 0.38 * (y - clamp(at.y, -0.8, 0.8)) + (input.uv.x - 0.5) * 2.0 * wide, y * up, 0.5, 1.0);
                if (output.strength < 0.01 || _SeaPlain > 0.5) output.positionCS = float4(2.0, 2.0, 2.0, 1.0);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half mid = 1.0 - abs(input.uv.x * 2.0 - 1.0);
                half a = SAMPLE_TEXTURE2D(_Shaft, sampler_Shaft, input.uv).a * smoothstep(0.02, 1.0, input.uv.y) * smoothstep(0.0, 0.9, mid);
                // The mockup adds it to the picture's finished numbers, this to the light itself: 0.6 of it looks the same.
                half3 light = _Tone.rgb * _Tone.rgb * half3(1.0, 0.9, 0.62) * a * input.strength * _Tone.a;
                return half4(LinearToSRGB(light) * 0.6, 1.0);
            }
            ENDHLSL
        }
    }
}
