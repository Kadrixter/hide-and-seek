// Lobby TV ambient light: the glow on the wall behind the set and the LED strips (LobbyTvAmbient).
// Unlit, additive, no depth write; the texture already holds the light (colour x falloff).
Shader "HideAndSeek/TvHalo"
{
    Properties
    {
        _MainTex ("Light", 2D) = "black" {}
        _Gain ("Gain", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Off
        Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Gain;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed3 c = tex2D(_MainTex, i.uv).rgb * _Gain;
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
