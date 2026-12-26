// A day's sky behind everything (a camera's Skybox): from the fog's colour at the horizon, where the sea melts into it,
// to _Zenith overhead. The sun stands low, where a camera sees it, always on the side the main light shines from.
Shader "Game/Sky"
{
    Properties
    {
        _Zenith ("Overhead", Color) = (0.11, 0.455, 0.863, 1)
        _Glow ("The glow round the sun, as numbers", Vector) = (1, 0.86, 0.55, 0)
        _Sun ("Sun (see-through for none)", Color) = (1, 0.978, 0.868, 1)
        _SunHeight ("Sun's height over the horizon (slope)", Range(0, 2)) = 0.12
    }

    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith;
                half4 _Glow;
                half4 _Sun;
                float _SunHeight;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.direction = positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.direction), light = _MainLightPosition.xyz;
                float2 side = light.xz;
                float3 sun = normalize(float3(side.x, _SunHeight * length(side), side.y));
                float facing = max(dot(dir, sun), 0.0);
                float3 color = lerp(unity_FogColor.rgb, _Zenith.rgb, 1.0 - exp(-max(dir.y, 0.0) * 5.5));
                // No glow under the horizon, where the far sea is only the fog's colour.
                color += _Glow.rgb * smoothstep(-0.08, 0.0, dir.y) * (pow(facing, 40.0) * 0.35 + pow(facing, 400.0) * 0.4);
                return half4(lerp(color, _Sun.rgb, smoothstep(0.9981, 0.9984, facing) * _Sun.a), 1.0);
            }
            ENDHLSL
        }
    }
}
