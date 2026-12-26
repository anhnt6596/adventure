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
        _Light ("What falls on it, as numbers (rgb); the sun or moon on its ripples (a). By day all 1", Vector) = (1, 1, 1, 1)
        [Toggle] _Far ("Seen from far off (the lobby's island): broad swell, white caps, wide surf", Float) = 0
        _Ship ("A ship under sail (x, z, her size, how much way she has on)", Vector) = (0, 0, 1, 0)
        _Astern ("The way her stern points (x, z)", Vector) = (1, 0, 0, 0)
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
            #include "Wake.hlsl"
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
                half4 _Light;
                float _Far;
                float4 _Ship;
                float4 _Astern;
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

            // The white water of a ship under sail (Wake), at p. fade: less than 1 for a longer track.
            float ShipFoam(float2 p, float t, float fade)
            {
                if (_Ship.w <= 0.0) return 0.0;
                float2 from = (p - _Ship.xy) / _Ship.z;
                float churn = Noise(p * 1.8 + t * 0.3) * 0.6 + Noise(p * 4.1) * 0.4;
                return Wake(float2(from.y * _Astern.x - from.x * _Astern.y, dot(from, _Astern.xy)), _Ship.w, churn, fade) * saturate(_Ship.w * 2.0);
            }

            // The same sea for an eye a hundred units away, where the ripples above are too small to be seen. The numbers
            // are the home island mockup's (Docs/ui-mockups/island.js): keep them in step.
            half4 FarSea(float2 p, float3 positionWS)
            {
                float t = _Time.y;
                float2 uv = (p - _Area.xy) / _Area.zw;
                float depth = all(uv > 0.0) && all(uv < 1.0) ? SAMPLE_TEXTURE2D_LOD(_DepthTex, sampler_DepthTex, uv, 0).r * 6.0 : 6.0;

                const float k = 0.4, e = 0.08;
                float r0 = Ripples(p * k, t * 0.7);
                float3 N = normalize(float3(-(Ripples((p + float2(e, 0.0)) * k, t * 0.7) - r0) / e * 0.24, 1.0,
                                            -(Ripples((p + float2(0.0, e)) * k, t * 0.7) - r0) / e * 0.24));
                float3 eye = GetCameraPositionWS();
                float3 V = normalize(eye - positionWS), L = normalize(_MainLightPosition.xyz);

                float3 col = lerp(_Shallow.rgb, _Mid.rgb, smoothstep(0.4, 2.8, depth));
                float broad = Noise(p * 0.045 + t * 0.02) * 0.65 + Noise(p * 0.11 - t * 0.03) * 0.35;
                col = lerp(col, _Deep.rgb, smoothstep(2.8, 5.5, depth) * (0.25 + 0.55 * broad));
                col *= 1.0 + (dot(N, L) - L.y) * 1.1;
                float alpha = lerp(0.08, 0.95, smoothstep(0.3, 5.0, depth));
                float fres = pow(1.0 - saturate(dot(N, V)), 4.0);
                col = lerp(col, _Sky.rgb, fres * 0.55);
                alpha = max(alpha, fres * 0.8);
                float spec = pow(max(dot(N, normalize(L + V)), 0.0), 260.0) * 0.9;
                col += float3(1.0, 0.94, 0.79) * spec;
                alpha = max(alpha, min(spec, 1.0));

                // Foam: at the water's edge, along the rocks and cliffs, lines rolling in, white caps far from the eye.
                float lace = Noise(p * 1.1 + t * 0.2) * 0.6 + Noise(p * 2.7 - t * 0.1) * 0.4;
                float coast = smoothstep(0.5, 0.72, depth) * (1.0 - smoothstep(0.95, 1.2 + 0.5 * lace + 0.15 * sin(t * 1.3 + lace * 6.0), depth));
                float foam = max(1.0 - smoothstep(0.05, 0.2, depth), coast * (0.55 + 0.6 * lace));
                float roll = smoothstep(0.86, 1.0, frac(depth * 0.75 - t * 0.16 + lace * 0.35))
                           * smoothstep(1.2, 1.6, depth) * (1.0 - smoothstep(2.2, 4.6, depth));
                foam = max(foam, roll * smoothstep(0.3, 0.6, lace) * 0.6);
                foam = max(foam, smoothstep(0.79, 0.87, Noise(p * float2(0.22, 0.85) + t * 0.14)) * smoothstep(0.45, 0.75, Noise(p * 0.07 + t * 0.03 + 7.0))
                               * smoothstep(3.0, 5.0, depth) * smoothstep(40.0, 95.0, distance(eye, positionWS)) * 0.6);
                foam = saturate(max(foam, ShipFoam(p, t, 0.4)));
                col = lerp(col, float3(0.93, 0.98, 1.0), foam);
                return half4(GameFog(GameCloudShade(col, positionWS), positionWS), max(alpha, foam * 0.95));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (_Far > 0.5) return FarSea(input.positionOS.xz, input.positionWS);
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
                half spec = pow(max(dot(N, normalize(L + V)), 0.0), 260.0) * 0.9 * _Light.a;
                alpha = max(alpha, min(spec, 1.0));

                float wob = Noise(xz * 0.8 + t * 0.2);
                float shore = 1.0 - smoothstep(0.05, 0.3 + 0.08 * sin(t * 1.6 + wob * 6.0), depth);
                float roll = smoothstep(0.94, 1.0, frac(depth * 2.2 - t * 0.35 + wob * 0.4)) * (1.0 - smoothstep(0.25, 0.7, depth));
                float foam = saturate(shore + roll * 0.7) * (0.55 + 0.45 * Noise(xz * 3.0 + t));
                foam = saturate(max(foam, ShipFoam(xz, t, 1.0)));
                col = lerp(col, half3(0.97, 0.99, 1.0), foam) * _Light.rgb + half3(1.0, 0.97, 0.9) * (spec * (1.0 - foam));
                alpha = max(alpha, foam * 0.95);

                return half4(GameFog(GameCloudShade(col, input.positionWS), input.positionWS), alpha);
            }
            ENDHLSL
        }
    }
}
