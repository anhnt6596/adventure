// Flat colour lit in three hard bands, for the 3D placeholders that share the screen with 2D sprites: no
// specular, no gradients. The light comes from the same sun the ground shadows are sheared by
// (_SunGroundDir, set by ShadowSun), so the lit side of a model always faces away from its shadow.
//
// _Fade below 1 dissolves it in an ordered dither: still opaque, so overlapping boxes never sort against
// each other the way a blended fade would.
Shader "Battle/BandedLit"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _Bright ("Lit band", Range(0, 1.5)) = 1
        _Mid ("Side band", Range(0, 1.5)) = 0.8
        _Dark ("Shade band", Range(0, 1.5)) = 0.62
        _Fade ("Fade", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 normal : TEXCOORD0; };

            float4 _BaseColor;
            float _Bright, _Mid, _Dark, _Fade;
            static const float Bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            float4 _SunGroundDir;   // ground shear per unit height; the light travels along (x, -1, y)

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                uint2 cell = uint2(i.pos.xy) % 4;
                clip(_Fade - (Bayer[cell.y * 4 + cell.x] + 0.5) / 16.0);

                float3 toSun = normalize(float3(-_SunGroundDir.x, 1.0, -_SunGroundDir.y));
                float ndl = dot(normalize(i.normal), toSun);
                float band = ndl > 0.75 ? _Bright : (ndl > 0.25 ? _Mid : _Dark);
                return float4(_BaseColor.rgb * band, 1.0);
            }
            ENDCG
        }
    }
}
