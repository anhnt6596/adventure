// Standard transparent sprite shader (tex × tint) plus a flash: lerps the output colour toward
// _FlashColor by _FlashAmount. A plain SpriteRenderer.color multiply can't brighten to white; this can.
// Drive _FlashAmount (and _FlashColor) per-renderer via a MaterialPropertyBlock (see HitFlash).
Shader "Sprite/Flash"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FlashColor ("Flash Color", Color) = (1,1,1,1)
        _FlashAmount ("Flash Amount", Range(0,1)) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Assets/Framework/World/Runtime/Shaders/MapEdgeFog.hlsl"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _FlashColor;
            float _FlashAmount;

            v2f vert (appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.worldPos = mul(unity_ObjectToWorld, IN.vertex).xyz;
                UNITY_TRANSFER_FOG(OUT, OUT.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;   // SpriteRenderer.color rides the vertex colour
                return OUT;
            }

            fixed4 frag (v2f IN) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, IN.texcoord) * IN.color;
                c.rgb = lerp(c.rgb, _FlashColor.rgb, _FlashAmount);   // push toward the flash colour
                UNITY_APPLY_FOG(IN.fogCoord, c);
                c.rgb = lerp(c.rgb, unity_FogColor.rgb, MapEdgeFog(IN.worldPos));
                return c;
            }
            ENDCG
        }
    }
}
