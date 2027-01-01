// The foam a ship leaves on the sea (ShipWake.cs), as Docs/ui-mockups/sea-wake.js draws it: white, with a pale blue border and
// a hard edge, falling apart as it ages. Keep the numbers in step.
Shader "Game/ShipWake"
{
    Properties
    {
        [NoScaleOffset] _FoamTex ("How long the foam holds out at each spot (r)", 2D) = "white" {}
        _Light ("What falls on it", Vector) = (1, 1, 1, 1)
        _Tile ("How far along it one length of the picture reaches: arms, middle", Vector) = (3, 4, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-40" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "GameLit.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            TEXTURE2D(_FoamTex);
            SAMPLER(sampler_FoamTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Light;
                float4 _Tile;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 across : TEXCOORD0;   // across the strip 0-1; which: 0 and 1 the arms, 2 the middle
                float3 old : TEXCOORD1;      // how far she had come, how strong (0-1), how aged (0-1)
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 foam : TEXCOORD0;     // across, along the picture, how much white is left, how much of its border
                float3 positionWS : TEXCOORD1;
                float mid : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 old = input.old;
                float left = max(0.0, 1.0 - old.z);
                output.mid = step(1.5, input.across.y);
                output.foam = output.mid > 0.5
                    ? float4(input.across.x, old.x / _Tile.y + 0.5, old.y * (1.3 - 1.5 * old.z), old.y * (1.95 - 1.7 * old.z))
                    : float4(input.across.x, old.x / _Tile.x + input.across.y * 0.46, old.y * 1.35 * pow(left, 0.9),
                             old.y * 1.5 * pow(max(0.0, 1.0 - 0.8 * old.z), 1.1) * step(0.001, left));
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            float Picture(float x, float y) { return SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, float2(x, y)).r; }

            float Band(float x, float m) { return (0.3 + 0.7 * m) * (0.25 + 0.75 * saturate(min(x, 1.0 - x) * 4.9)); }

            float Edge(float v)
            {
                float f = max(fwidth(v), 0.004);
                return smoothstep(0.3 - f, 0.3 + f, v);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float x = input.foam.x, y = input.foam.y, inner = (x - 0.5) / 0.556 + 0.5, side = 2.0 * x - 1.0;
                float churn = (0.12 + 0.88 * pow(abs(Picture(x * 0.8 + 0.1, y)), 0.4545)) * (0.55 + 0.6 * Picture(x * 0.45 + 0.3, y * 0.43)) * (1.0 - side * side);
                float within = step(0.0, inner) * step(inner, 1.0);
                float band = Band(saturate(inner), pow(abs(Picture(saturate(inner), y)), 0.4545)) * within, border = Band(x, pow(abs(Picture(x, y)), 0.4545));
                bool mid = input.mid > 0.5;
                float white = Edge((mid ? churn : band) * input.foam.z), blue = Edge((mid ? churn : border) * input.foam.w);
                float3 color = lerp(float3(0.27, 0.72, 0.87), 1.0, white) * _Light.rgb;
                return half4(GameDistanceFog(color, input.positionWS), max(white, blue * 0.8));
            }
            ENDHLSL
        }
    }
}
