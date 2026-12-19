// The sea as the cat island's mockup draws it (Docs/ui-mockups/cat-island.html): clear and turquoise in the shallows
// so the seabed shows, deep blue further out; foam where it meets the shore and lines of it rolling in; small waves,
// ripples catching the sun, the sky in it at a grazing look; fogged like every other surface (GameFog).
// The numbers are the mockup's own (calm ripples, a tight sun glint, thin foam lines close in): keep them in step.
// The depth comes from _DepthTex (r: depth / 6 units) laid over _Area, in the mesh's own x and z.
Shader "Game/Water"
{
    Properties
    {
        _DepthTex ("Depth (r = depth / 6)", 2D) = "black" {}
        _Area ("Depth area (x0, z0, size x, size z)", Vector) = (0, 0, 1, 1)
        _Shallow ("Shallow", Color) = (0.373, 0.890, 0.839, 1)
        _Mid ("Mid", Color) = (0.141, 0.651, 0.839, 1)
        _Deep ("Deep", Color) = (0.078, 0.376, 0.620, 1)
        _Sky ("Sky", Color) = (0.749, 0.902, 0.969, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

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

            TEXTURE2D(_DepthTex);
            SAMPLER(sampler_DepthTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _DepthTex_ST;
                float4 _Area;
                half4 _Shallow;
                half4 _Mid;
                half4 _Deep;
                half4 _Sky;
            CBUFFER_END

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
                float t = _Time.y;
                float3 p = input.positionOS.xyz;
                p.y += sin(p.x * 0.35 + t * 1.1) * 0.035 + sin(p.z * 0.5 - t * 0.9) * 0.03;
                output.positionOS = p;
                output.positionWS = TransformObjectToWorld(p);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = _Time.y;
                float2 xz = input.positionOS.xz;
                float2 uv = (xz - _Area.xy) / _Area.zw;
                bool inside = all(uv >= 0.0) && all(uv <= 1.0);
                float depth = inside ? SAMPLE_TEXTURE2D(_DepthTex, sampler_DepthTex, uv).r * 6.0 : 4.4;   // outside the field: the open depth, as the seabed there

                float e = 0.08;
                float r0 = Ripples(xz, t);
                float3 n = normalize(float3(-(Ripples(xz + float2(e, 0.0), t) - r0) / e * 0.07, 1.0,
                                            -(Ripples(xz + float2(0.0, e), t) - r0) / e * 0.07));
                float3 N = normalize(TransformObjectToWorldDir(n));
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);
                float3 L = normalize(_MainLightPosition.xyz);

                half3 col = lerp(_Shallow.rgb, _Mid.rgb, smoothstep(0.4, 2.8, depth));
                col = lerp(col, _Deep.rgb, smoothstep(2.8, 5.5, depth));
                half alpha = lerp(0.08, 0.88, smoothstep(0.3, 5.0, depth));
                half fres = pow(1.0 - saturate(dot(N, V)), 4.0);
                col = lerp(col, _Sky.rgb, fres * 0.55);
                alpha = max(alpha, fres * 0.8);
                half spec = pow(max(dot(N, normalize(L + V)), 0.0), 260.0) * 0.9;
                col += half3(1.0, 0.97, 0.9) * spec;
                alpha = max(alpha, min(spec, 1.0));

                float wob = Noise(xz * 0.8 + t * 0.2);
                float shore = 1.0 - smoothstep(0.05, 0.3 + 0.08 * sin(t * 1.6 + wob * 6.0), depth);
                float roll = smoothstep(0.94, 1.0, frac(depth * 2.2 - t * 0.35 + wob * 0.4)) * (1.0 - smoothstep(0.25, 0.7, depth));
                float foam = saturate(shore + roll * 0.7) * (0.55 + 0.45 * Noise(xz * 3.0 + t));
                col = lerp(col, half3(0.97, 0.99, 1.0), foam);
                alpha = max(alpha, foam * 0.95);

                return half4(GameFog(col, input.positionWS), alpha);
            }
            ENDHLSL
        }
    }
}
