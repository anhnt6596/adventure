// The water of the sea (DepthSea.hlsl): clear in the shallows, deep blue further out; one long swell, glitter on its crests,
// surf that runs up the shore and slides back, foam round what stands in it. The floor is drawn under it (SeaFloor.shader).
// In low graphics it is plain blue, and hides what lies under it.
Shader "Game/SeaWater"
{
    Properties
    {
        [NoScaleOffset] _DepthTex ("Depth (r = depth / 6), way out from land (g = units / 16), steepness (b), hollows (a)", 2D) = "white" {}
        _Area ("Depth area (x0, z0, size x, size z)", Vector) = (0, 0, 1, 1)
        _Place ("Turn (cos, sin) and shift into the depths", Vector) = (1, 0, 0, 0)
        _Bed ("Open depth, relief, lowest, sinking away", Vector) = (4.4, 0, 4.4, 0.12)
        _Move ("Seconds, run, depths count, sinks from", Vector) = (0, 0, 1, 55)
        _Murk ("Murk: less is clearer", Range(0.1, 2)) = 1
        _Rock ("Bare rock on steep faces", Range(0, 1)) = 0
        _Blocks ("Squares: how wide; fading before the picture's edge", Vector) = (2, 0, 0, 0)
        _Earth ("The island's earth", Color) = (0.39, 0.14, 0.05, 1)
        _Shallow ("Shallow", Color) = (0.373, 0.890, 0.839, 1)
        _Mid ("Mid", Color) = (0.141, 0.651, 0.839, 1)
        _Deep ("Deep", Color) = (0.078, 0.376, 0.620, 1)
        _Light ("What falls on it; glint", Vector) = (1, 1, 1, 1)
        _DeepTint ("Deep water's tint", Vector) = (1, 1, 1, 1)
        _Foam ("Foam; how clear", Vector) = (1, 1, 1, 1)
        _SunSide ("Toward the sun (x, z)", Vector) = (1, 0, 0, 0)
        _Hit ("Splash; a ship at 0, 0", Vector) = (0, 0, -1, 0)
    }

    SubShader
    {
        // Before every other see-through thing: smoke and clouds stand above it.
        Tags { "RenderType"="Transparent" "Queue"="Transparent-50" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SeaVert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ SEA_BLOCKS
            #include "DepthSea.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            // What foam is ragged by: in squares a quarter as wide as the land's, where the floor is in squares.
            float2 Bit(float2 p)
            {
                #if defined(SEA_BLOCKS)
                return (floor(p / _Blocks.x * 4.0) + 0.5) * _Blocks.x * 0.25;
                #else
                return p;
                #endif
            }

            // How far off, for foam that lies round a thing: a square there, as the land's.
            float Round(float2 off)
            {
                #if defined(SEA_BLOCKS)
                return max(abs(off.x), abs(off.y));
                #else
                return length(off);
                #endif
            }

            // Round the hull, round the rocks she passes, and where a shot falls.
            float MoreFoam(float2 at, float lace)
            {
                float foam = 0.0;
                if (_Hit.w > 0.5)
                {
                    float beam = 2.6 - 0.4 * (1.0 - smoothstep(-3.3, -2.8, at.y)) - 0.3 * smoothstep(2.9, 3.3, at.y);
                    foam = 1.0 - smoothstep(0.0, 0.2 + 0.25 * lace, max(max(abs(at.x) - beam, -3.3 - at.y), at.y - 3.3));
                    for (int i = 0; i < SEA_ROCKS; i++)
                        foam = max(foam, (1.0 - smoothstep(0.95, 1.2, Round(at - _Rocks[i].xy) / max(_Rocks[i].z, 0.01) + lace * 0.3)) * 0.95);
                }
                if (_Hit.z >= 0.0)
                {
                    float away = length(at - _Hit.xy), ring = away - _Hit.z * 4.2;
                    foam = max(foam, exp(-ring * ring * 5.0) * saturate(1.3 - _Hit.z * 0.8));
                    foam = max(foam, (1.0 - smoothstep(0.8, 1.5 + _Hit.z, away + lace * 0.7)) * saturate(1.6 - _Hit.z * 0.6));
                }
                return foam;
            }

            half4 Frag(SeaVaryings input) : SV_Target
            {
                UNITY_BRANCH
                if (_SeaPlain > 0.5) return half4(GameDistanceFog(SeaColour(SeaOpenLooks(input.at)) * _Light.rgb, input.positionWS), 1.0);
                float2 p = OnSea(input.at);
                float t = _Move.x, e = OutAt(input.at), away = distance(GetCameraPositionWS(), input.positionWS);
                #if defined(SEA_BLOCKS)
                // By how far out it is: from the depth right under it, a second picture of the squares would lie on the surface.
                float bed = lerp(0.4, _Bed.x, 1.0 - exp(-e / 11.0));
                #else
                float bed = BedAt(input.at);
                #endif
                float d = SeaLooks(input.at, bed);
                float3 col = SeaColour(d);
                float open = smoothstep(3.0, 14.0, e);
                // One swell, all of it going the same way: long soft bands, their crests bent by noise.
                float swell = 0.5 + 0.5 * sin(dot(p, float2(0.4104, 0.9119)) * 0.55 + SeaFbm(p * 0.03) * 5.0 - t * 0.7), crest = smoothstep(0.72, 1.0, swell);
                col *= 1.0 + 0.07 * (swell - 0.5) * open;
                // Glitter: on the crests only, in groups, near enough to be more than a pixel.
                float glitter = 0.0;
                if (crest * open * _Light.a > 0.0 && away < 70.0)
                {
                    float group = smoothstep(0.56, 0.72, SeaNoise(p * 0.13 + float2(t * 0.05, 7.0)).g);
                    float g = SeaNoise(p * float2(2.3, 3.6) + float2(t * 0.6, -t * 0.4)).r * SeaNoise(p * float2(2.9, 4.1) - float2(t * 0.45, t * 0.3)).g;
                    glitter = min(1.0, smoothstep(0.62, 0.7, g) * crest * group * open * _Light.a * (1.0 - smoothstep(45.0, 70.0, away)));
                    col = lerp(col, float3(1.1, 1.07, 0.98), glitter * 0.9);
                }
                // Surf: a wave runs up the beach, stops, breaks up and slides back; no two stretches of shore at the same moment.
                float foam = 0.0;
                if (e < 7.0)
                {
                    float2 stretch = p, bit = Bit(p);
                    float wavy = 0.9;
                    #if defined(SEA_BLOCKS)
                    // As the land is: a straight piece of wave to each of its squares, broken up in squares a quarter as wide.
                    stretch = (floor(p / _Blocks.x) + 0.5) * _Blocks.x;
                    wavy = 0.0;
                    #endif
                    float where = SeaNoise(stretch * 0.09 + 30.0).r, bits = SeaFbm(bit * 1.1 + float2(t * 0.12, -t * 0.09));
                    float beat = frac(t * 0.13 + where * 1.6);
                    float front = lerp(4.2, 0.3, smoothstep(0.0, 0.62, beat)) + smoothstep(0.62, 1.0, beat) * 0.9 + (bits - 0.5) * wavy;
                    float strength = smoothstep(0.0, 0.25, beat) * (1.0 - smoothstep(0.68, 1.0, beat));
                    float edge = smoothstep(front - 0.1, front, e) * (1.0 - smoothstep(front + 0.12, front + 0.4, e));
                    float lacy = smoothstep(0.0, 0.2, e - front) * (1.0 - smoothstep(0.2, 1.7, e - front)) * smoothstep(0.5, 0.6, bits);
                    float rim = 1.0 - smoothstep(-0.1, 0.95, e - (bits - 0.5) * 0.84);
                    foam = saturate(max(rim * 0.9, max(edge * smoothstep(0.36, 0.48, bits) * 0.9, lacy * 0.55) * strength));
                }
                if (_Hit.w > 0.5 || _Hit.z >= 0.0)
                {
                    float2 bit = Bit(p);
                    foam = saturate(max(foam, MoreFoam(input.at, SeaNoise(bit * 2.2 + t * 0.3).r * 0.6 + SeaNoise(bit * 5.0).g * 0.4)));
                }
                col = lerp(col, _Foam.rgb, foam);
                float alpha = lerp(0.24, 0.68, smoothstep(0.1, 5.5, d * _Murk));
                alpha = lerp(alpha, 0.94, (1.0 - _Foam.a) * 0.7 * smoothstep(0.3, 3.0, d));   // by night the floor sinks into the dark
                alpha = max(alpha, max(foam, glitter));
                return half4(GameDistanceFog(col * _Light.rgb, input.positionWS), alpha);
            }
            ENDHLSL
        }
    }
}
