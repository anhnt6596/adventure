// The floor of the sea (DepthSea.hlsl). No mesh is built for it: each pixel follows its line of sight down through the
// depths to where it meets the floor, draws the sand, reef and rippling light there, lit and shaded as every other thing
// is, and writes that place's own depth, so posts, rocks and hulls stand in it. In low graphics none is drawn: the water hides it.
Shader "Game/SeaFloor"
{
    Properties
    {
        [NoScaleOffset] _DepthTex ("Depth (r = depth / 6), way out from land (g = units / 16), steepness (b), hollows (a)", 2D) = "white" {}
        [NoScaleOffset] _LiesTex ("How the open floor lies, a point a square", 2D) = "gray" {}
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
        _DeepTint ("Deep water's tint; ripples of light", Vector) = (1, 1, 1, 1)
        _Foam ("Foam; how clear", Vector) = (1, 1, 1, 1)
        _SunSide ("Toward the sun (x, z)", Vector) = (1, 0, 0, 0)
        _Hit ("Splash; a ship at 0, 0", Vector) = (0, 0, -1, 0)
    }

    SubShader
    {
        // After all that is solid and the sky, before every see-through thing.
        Tags { "RenderType"="Opaque" "Queue"="Transparent-60" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ SEA_BLOCKS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "DepthSea.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            SeaVaryings Vert(SeaAttributes input)
            {
                SeaVaryings output = SeaVert(input);
                if (_SeaPlain > 0.5) output.positionCS = float4(2.0, 2.0, 2.0, 1.0);   // out of the picture
                return output;
            }

            // A net of light: the distance between the two nearest of drifting points, thin near the cells' edges.
            float Net(float2 p, float t)
            {
                float2 i = floor(p), f = p - i;
                float a = 8.0, b = 8.0;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 c = float2(x, y), q = SAMPLE_TEXTURE2D_LOD(_SeaNoise, sampler_SeaNoise, (i + c + 0.5) / 256.0, 0).rg;
                        float d = length(c + 0.5 + 0.42 * sin(t + 6.283 * q) - f);
                        if (d < a) { b = a; a = d; }
                        else if (d < b) b = d;
                    }
                return b - a;
            }

            // The floor at q, D deep as it looks, through that much murk, before the light falls on it.
            float3 FloorAt(float2 q, float D)
            {
                // Sand in patches, broad ones and small, pale and warm against darker and cooler; grains and shell bits close by.
                float broad = smoothstep(0.32, 0.68, SeaFbm(q * 0.3)), small = SeaFbm(q * 1.1 + 11.0);
                float3 sand = float3(0.84, 0.76, 0.55) * lerp(float3(0.66, 0.74, 0.8), float3(1.08, 1.05, 1.0), broad) * (0.84 + 0.32 * small)
                            * (0.95 + 0.1 * SeaNoise(q * 5.0).b);
                #if !defined(SEA_BLOCKS)
                // Weed and reef: ragged patches, sparse by the shore, more of them further down.
                float grown = SeaFbm(q * 0.22 + 20.0) + 0.16 * (small - 0.5);
                float reef = smoothstep(0.0, 0.07, grown - lerp(0.62, 0.53, smoothstep(0.5, 3.0, D))) * smoothstep(0.35, 0.8, D);
                sand = lerp(sand, float3(0.0252, 0.2122, 0.1878) * (0.7 + 0.6 * SeaNoise(q * 1.3).a), reef * 0.85);
                #endif
                float t = _Move.x;
                if (D < 6.5 && _DeepTint.a > 0.01)
                {
                    float2 warp = (SeaNoise(q * 0.5 + t * 0.1).rg - 0.5) * 0.9;
                    float light = (1.0 - smoothstep(0.0, 0.26, Net(q * 0.6 + warp, t * 0.8))) * smoothstep(0.3, 0.7, SeaNoise(q * 0.17 - t * 0.04).b);
                    sand += light * _DeepTint.a * float3(0.34, 0.38, 0.3) * (1.0 - smoothstep(1.5, 6.5, D)) * smoothstep(0.05, 0.4, D);
                }
                return sand * lerp(1.0, 1.3, smoothstep(0.0, 0.5, D)) * exp(-D * float3(0.42, 0.08, 0.05));   // light is lost on the way down and back, red first
            }

            #if defined(SEA_BLOCKS)
            // From one square to the next along the line of sight, to the top or the side that it meets: how deep that is. side:
            // which way the line went into it, 0 on a top. kept: 0 where the picture ends: the deep, with no floor to look for.
            float ToSquare(float2 at, float2 slide, out float2 cell, out float2 side, out float kept)
            {
                float2 go = slide, from = OnSea(at), laid = Laid(from);
                _ByRock = false;
                if (_Hit.w > 0.5)
                    for (int r = 0; r < SEA_ROCKS; r++)
                    {
                        float2 to = _Rocks[r].xy - at;
                        to -= slide * clamp(dot(to, slide) / max(0.01, dot(slide, slide)), 0.0, 7.0);
                        if (_Rocks[r].z > 0.0 && dot(to, to) < 400.0) _ByRock = true;
                    }
                go = float2(abs(go.x) < 0.0001 ? 0.0001 : go.x, abs(go.y) < 0.0001 ? 0.0001 : go.y);
                float2 way = sign(go), each = _Blocks.x / abs(go), toEnd = min(laid - _Area.xy, _Area.xy + _Area.zw - laid);
                cell = floor(from / _Blocks.x);
                side = 0.0;
                float2 next = ((cell + max(way, 0.0)) * _Blocks.x - from) / go;
                kept = _Blocks.y > 0.0 ? smoothstep(0.0, _Blocks.y, min(toEnd.x, toEnd.y)) : 1.0;
                if (kept <= 0.0) return _Bed.z;
                float d = SquareAt(cell);
                for (int i = 0; i < 24; i++)
                {
                    float h = min(next.x, next.y);
                    if (d <= h) break;
                    float2 over = next.x < next.y ? float2(1.0, 0.0) : float2(0.0, 1.0);
                    cell += over * way;
                    next += over * each;
                    float there = SquareAt(cell);
                    if (there < h)
                    {
                        side = over * way;
                        return h;
                    }
                    d = there;
                }
                return d;
            }

            // Bare rock: sides in layers, tops each a shade of its own.
            float3 SquareShade(float3 floorColour, float2 q, float d, float D, float2 cell, float2 side)
            {
                float vein = SeaFbm(OnSea(q) * 0.9 + 4.0);
                if (any(side != 0.0))
                {
                    // The island's own earth in it near the top, light towards the sun and dark away from it.
                    float layer = 0.86 + 0.28 * SeaNoise(float2(floor(d / 0.5) * 3.7, 1.3) + cell * 0.31).r, sunny = dot(-side, _SunSide.xy);
                    float3 stone = lerp(float3(0.12, 0.08, 0.068), float3(0.25, 0.175, 0.145), vein);
                    stone = lerp(stone, _Earth.rgb * 0.6, 0.5 * (1.0 - smoothstep(0.4, 2.0, d)));
                    if (SquareAt(cell) < 0.1) stone = lerp(_Earth.rgb * 0.9, stone, smoothstep(0.3, 3.0, d));   // the island's own wall, going on down
                    stone *= layer * exp(-D * _Murk * float3(0.42, 0.08, 0.05));
                    floorColour = lerp(floorColour, stone, 0.95) * (0.72 + 0.28 * sunny);
                }
                else
                {
                    // Sand only on some squares close under the surface; dark at the foot of a higher one, a light rim over a lower one.
                    float2 in_ = OnSea(q) / _Blocks.x - cell - 0.5, to = sign(in_), edge = 0.5 - abs(in_);
                    float sandy = 0.5 * (1.0 - smoothstep(0.6, 1.3, d)) * smoothstep(0.42, 0.5, SeaNoise(cell * 0.43 + 5.0).a);
                    floorColour *= lerp(float3(0.56, 0.4, 0.48) * (0.7 + 0.6 * vein), float3(1.12, 0.94, 0.72), sandy);
                    float ax = SquareAt(cell + float2(to.x, 0.0)) - d, az = SquareAt(cell + float2(0.0, to.y)) - d;
                    float foot = max(step(ax, -0.1) * (1.0 - smoothstep(0.0, 0.3, edge.x)), step(az, -0.1) * (1.0 - smoothstep(0.0, 0.3, edge.y)));
                    float lip = max(step(0.1, ax) * step(edge.x, 0.05), step(0.1, az) * step(edge.y, 0.05));
                    floorColour *= (0.92 + 0.16 * SeaNoise(cell * 0.37 + 2.0).b) * (1.0 - 0.42 * foot) * (1.0 + 0.16 * lip);
                }
                return floorColour;
            }
            #endif

            half4 Frag(SeaVaryings input, out float depth : SV_Depth) : SV_Target
            {
                // Down the line of sight in steps, then to the crossing between the last two.
                float2 at = input.at;
                float3 ray = normalize(float3(at.x, 0.0, at.y) - SeaEye());
                float2 slide = ray.xz / max(0.2, -ray.y);
                #if defined(SEA_BLOCKS)
                float2 cell, side;
                float kept, d = ToSquare(at, slide, cell, side, kept);
                #else
                float h0 = 0.0, d0 = BedAt(at), h1 = h0, d1 = d0;
                clip(d0 - 0.0001);   // land stands here
                const int steps = 5;
                for (int i = 1; i <= steps; i++)
                {
                    float k = (float)i / steps;
                    h1 = _Bed.z * k * (k * 0.5 + 0.5);
                    d1 = BedAt(at + slide * h1);
                    if (h1 >= d1) break;
                    h0 = h1;
                    d0 = d1;
                }
                // Broken ground: closer still, or its edges smear.
                int finer = _Rock <= 0.0 ? 0 : 3;
                for (int f = 0; f < finer; f++)
                {
                    float hm = (h0 + h1) * 0.5, dm = BedAt(at + slide * hm);
                    if (hm >= dm) { h1 = hm; d1 = dm; }
                    else { h0 = hm; d0 = dm; }
                }
                float over = max(0.0, d0 - h0), below = max(0.0, h1 - d1), d = lerp(h0, h1, over / max(0.0001, over + below));
                #endif
                float2 q = at + slide * d;
                float D = SeaLooks(q, d);
                #if defined(SEA_BLOCKS)
                D = lerp(36.0, D, kept);
                #endif

                float3 positionWS = TransformObjectToWorld(float3(q.x, -d, q.y));
                float4 clipAt = TransformWorldToHClip(positionWS);
                depth = clipAt.z / clipAt.w;
                #if !UNITY_REVERSED_Z
                depth = depth * 0.5 + 0.5;
                #endif

                float3 albedo = FloorAt(OnSea(q), D * _Murk);
                #if defined(SEA_BLOCKS)
                albedo = SquareShade(albedo, q, d, D, cell, side);
                #else
                // The side of a bank turned from the sun is darker.
                if (_Bed.y > 0.0) albedo *= clamp(1.0 + 0.55 * (BedAt(q + _SunSide.xy * 1.1) - d), 0.55, 1.3);
                if (_Rock > 0.0)
                {
                    // Bare rock on the steep faces, dark in the cracks and at the foot of a slab, light along its edge.
                    float4 laid = SAMPLE_TEXTURE2D_LOD(_DepthTex, sampler_DepthTex, (InDepths(q) - _Area.xy) / _Area.zw, 0);
                    float vein = SeaFbm(OnSea(q) * 0.9 + 4.0), bare = smoothstep(0.2, 0.42, laid.b + (vein - 0.5) * 0.24) * _Rock;
                    float3 stone = lerp(float3(0.13, 0.11, 0.09), float3(0.33, 0.27, 0.2), vein) * exp(-D * _Murk * float3(0.42, 0.08, 0.05));
                    albedo = lerp(albedo, stone, bare * 0.95) * clamp(1.0 - _Rock * 2.8 * (laid.a - 0.502), 0.25, 1.45);
                }
                #endif
                half3 color = GameShade(albedo, half3(0, 1, 0), positionWS, input.positionCS, GAME_DEFAULT_SMOOTHNESS, GAME_DEFAULT_METALLIC);
                // How much of the floor is still seen; the rest is the water's own colour.
                float murk = D * _Murk, seen = (1.0 - smoothstep(14.0, 20.0, murk)) * exp(-0.12 * max(0.0, murk - 3.0));
                #if defined(SEA_BLOCKS)
                seen *= kept;
                #endif
                color = lerp(SeaColour(D) * 1.1 * _Light.rgb, color, seen);
                return half4(GameDistanceFog(color, input.positionWS), 1.0);
            }
            ENDHLSL
        }
    }
}
