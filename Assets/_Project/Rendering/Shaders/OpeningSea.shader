// The open sea of the opening (OceanStage), as Docs/ui-mockups/opening.html draws it: one plane under the ship, with
// her wake, the ring a cannonball leaves, foam round the rocks that pass and the cat island's own shallows. The numbers
// are the mockup's; keep them in step. The plane lies unturned at the stage's origin, so its x and z are the stage's.
Shader "Game/OpeningSea"
{
    Properties
    {
        [NoScaleOffset] _ShoreTex ("The island's depth (r = depth / 6)", 2D) = "white" {}
        _ShoreArea ("Depth area (x0, z0, size x, size z), island's frame", Vector) = (0, 0, 1, 1)
        _Isle ("Island (x, z, yaw in radians, in sight)", Vector) = (0, 0, 0, 0)
        _Hit ("Splash (x, z, seconds since, none below 0)", Vector) = (0, 0, -1, 0)
        _Clock ("Seconds", Float) = 0
        _Run ("How far the ship has sailed", Float) = 0
        _Way ("How much way she has on (0-1)", Float) = 1
        _Shallow ("Shallow", Color) = (0.373, 0.890, 0.839, 1)
        _Mid ("Mid", Color) = (0.141, 0.651, 0.839, 1)
        _Deep ("Deep", Color) = (0.078, 0.376, 0.620, 1)
        _Sky ("Sky", Color) = (0.749, 0.902, 0.969, 1)
    }

    SubShader
    {
        // Before every other see-through thing: the clouds and the smoke stand above it.
        Tags { "RenderType"="Transparent" "Queue"="Transparent-50" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "GameLit.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            TEXTURE2D(_ShoreTex);
            SAMPLER(sampler_ShoreTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _ShoreArea;
                float4 _Isle;
                float4 _Hit;
                float _Clock;
                float _Run;
                float _Way;
                half4 _Shallow;
                half4 _Mid;
                half4 _Deep;
                half4 _Sky;
            CBUFFER_END

            #define ROCKS 3
            float4 _Rocks[ROCKS];   // x, z, size

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1.0), f.x), f.y);
            }

            float Ripples(float2 p, float t)
            {
                return Noise(p * 0.6 + float2(t * 0.30, t * 0.20)) + 0.5 * Noise(p * 1.3 - float2(t * 0.45, -t * 0.1))
                     + 0.25 * Noise(p * 2.9 + float2(-t * 0.2, t * 0.5));
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionOS = input.positionOS.xyz;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // The water runs past the ship, which stays where she is.
                float2 at = input.positionOS.xz, p = float2(at.x, at.y - _Run);
                float t = _Clock, e = 0.08, r = Ripples(p, t);
                float3 N = normalize(float3(-(Ripples(p + float2(e, 0.0), t) - r) / e * 0.07, 1.0,
                                            -(Ripples(p + float2(0.0, e), t) - r) / e * 0.07));
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);
                float3 L = normalize(_MainLightPosition.xyz);

                float3 col = lerp(_Mid.rgb, _Deep.rgb, 0.42 + 0.2 * Noise(p * 0.09));
                // The island's shallows: into its frame, then its depth as its own sea has it.
                float2 off = at - _Isle.xy;
                float c = cos(_Isle.z), s = sin(_Isle.z);
                float2 there = float2(off.x * c - off.y * s, off.x * s + off.y * c);
                float2 uv = (there - _ShoreArea.xy) / _ShoreArea.zw;
                bool near = _Isle.w > 0.0 && all(uv > 0.0) && all(uv < 1.0);
                float depth = near ? SAMPLE_TEXTURE2D_LOD(_ShoreTex, sampler_ShoreTex, uv, 0).r * 6.0 : 6.0;
                float clear = smoothstep(0.3, 4.2, depth);
                col = lerp(_Shallow.rgb, col, smoothstep(0.4, 4.2, depth));
                col = lerp(col, _Sky.rgb, pow(1.0 - saturate(dot(N, V)), 4.0) * 0.55);
                col += float3(1.0, 0.97, 0.9) * pow(max(dot(N, normalize(L + V)), 0.0), 260.0)
                     * lerp(0.9, 0.22, smoothstep(12.0, 30.0, GetCameraPositionWS().y));

                // Foam: round the hull, the two arms of the bow wave, the churned track astern, crests here and there.
                float x = abs(at.x), z = at.y, behind = z + 4.3;
                float beam = 3.35 - 1.15 * (1.0 - smoothstep(-4.4, -1.5, z)) - 1.3 * smoothstep(2.6, 4.8, z);
                float side = max(max(x - beam, -4.35 - z), z - 4.75);
                float lace = Noise(p * 2.2 + t * 0.3) * 0.6 + Noise(p * 5.0) * 0.4;
                float foam = 1.0 - smoothstep(0.12 * _Way, lerp(0.16, 0.5, _Way) + 0.3 * lace * lerp(0.5, 1.0, _Way), side);
                if (behind > -0.4)
                {
                    float arm = (x - 2.5 - behind * 0.36) / (0.24 + behind * 0.05);
                    foam = max(foam, _Way * exp(-arm * arm * 1.4) * exp(-behind * 0.075)
                                   * smoothstep(0.44, 0.6, lace + 0.12 * exp(-behind * 0.2)));
                }
                if (z > 4.3)
                    foam = max(foam, _Way * (1.0 - smoothstep(1.2, 2.6 + 0.05 * z, x)) * exp(-(z - 4.3) * 0.07) * smoothstep(0.36, 0.66, lace));
                foam = max(foam, smoothstep(0.8, 0.86, Noise(p * float2(0.34, 1.5) + t * 0.12)) * smoothstep(0.5, 0.8, Noise(p * 0.12 + 7.0)) * 0.55);
                foam = max(foam, 1.0 - smoothstep(0.05, 0.34 + 0.08 * sin(t * 1.6 + Noise(at) * 6.0), depth));
                for (int i = 0; i < ROCKS; i++)
                {
                    float reach = length(at - _Rocks[i].xy) / max(_Rocks[i].z, 0.01) + lace * 0.35;
                    foam = max(foam, (1.0 - smoothstep(1.25, 1.75, reach)) * 0.95);
                }
                if (_Hit.z >= 0.0)
                {
                    float away = length(at - _Hit.xy), ring = away - _Hit.z * 4.2;
                    foam = max(foam, exp(-ring * ring * 5.0) * saturate(1.3 - _Hit.z * 0.8));
                    foam = max(foam, (1.0 - smoothstep(0.8, 1.5 + _Hit.z, away + lace * 0.7)) * saturate(1.6 - _Hit.z * 0.6));
                }
                foam = saturate(foam);
                col = lerp(col, float3(0.97, 0.99, 1.0), foam * 0.92);
                return half4(GameFog(col, input.positionWS), max(lerp(0.12, 1.0, clear), foam));
            }
            ENDHLSL
        }
    }
}
