// Rain and snow (Downfall): every streak or flake one quad of one mesh, its place worked out here from the clock, so nothing is moved or
// made while it falls. They fill a box about _At that stays where it is in the world as _At moves: what leaves one side comes in at the other.
// The numbers are the mockup's (Docs/ui-mockups/cat-island.html, falling).
Shader "Game/Falling"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 0.34)
        _Flake ("Flakes (1) or streaks (0)", Float) = 0
        _At ("The middle of the box", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Flake;
                float4 _At;
            CBUFFER_END

            static const float3 Box = float3(36.0, 18.0, 36.0);

            struct Attributes
            {
                float3 place : POSITION;    // in the box, 0 to 1
                float3 corner : TEXCOORD0;  // of its quad, -1 to 1 each way; its own pace
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 corner : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                float t = _Time.y, pace = input.corner.z;
                float3 p = input.place;
                float height = frac(p.y - t * pace * lerp(1.15, 0.085, _Flake)) * Box.y;
                float2 across = p.xz * Box.xz;
                // Rain comes down at a slant, snow sways.
                across += lerp(float2(height * 0.16, 0.0),
                               float2(sin(t * 0.9 * pace + p.z * 40.0) * 0.45, cos(t * 0.7 + p.x * 40.0) * 0.3), _Flake);
                across = (frac((across - _At.xz) / Box.xz) - 0.5) * Box.xz + _At.xz;
                float3 at = float3(across.x, _At.y + height - 1.0, across.y);

                float3 toEye = GetCameraPositionWS() - at;
                float away = length(toEye);
                toEye /= max(away, 0.001);
                float3 along = lerp(normalize(float3(0.16, 1.0, 0.0)), UNITY_MATRIX_V[1].xyz, _Flake);
                float3 side = normalize(cross(along, toEye));
                // Close to the eye a flake grows no more, or it would hide the field.
                float2 size = lerp(float2(0.011, 0.31), (0.0425 * pace * min(1.0, away / 20.0)).xx, _Flake);

                Varyings output;
                output.positionCS = TransformWorldToHClip(at + side * input.corner.x * size.x + along * input.corner.y * size.y);
                output.corner = input.corner.xy;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half flake = 1.0 - smoothstep(0.8, 1.0, length(input.corner));
                return half4(_Color.rgb, _Color.a * lerp(1.0, flake, _Flake));
            }
            ENDHLSL
        }
    }
}
