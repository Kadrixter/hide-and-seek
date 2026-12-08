// Klocek 2.0 wearables: colour from a tiny per-character atlas (uv0 = first colour, uv2 = second colour), surface from a
// shared array of patterns (uv1 = repeating tile coordinates + the slice). Pattern channels: R = brightness (0.5 = as
// is), G = mix towards the second colour, B = smoothness, A = glow.
Shader "HideAndSeek/KlocekWear"
{
    Properties
    {
        _MainTex ("Colour atlas", 2D) = "white" {}
        _PatternTex ("Patterns", 2DArray) = "" {}
        _GlossScale ("Gloss scale", Range(0, 2)) = 1
        _GlowScale ("Glow scale", Range(0, 3)) = 0.9
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert nolightmap nodynlightmap nometa
        #pragma target 3.5
        #pragma require 2darray

        sampler2D _MainTex;
        UNITY_DECLARE_TEX2DARRAY(_PatternTex);
        half _GlossScale, _GlowScale;

        struct Input
        {
            float2 colA;
            float2 colB;
            float3 pat;
        };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.colA = v.texcoord.xy;
            o.pat = v.texcoord1.xyz;
            o.colB = v.texcoord2.xy;
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 d = UNITY_SAMPLE_TEX2DARRAY(_PatternTex, float3(IN.pat.xy, floor(IN.pat.z + 0.5)));
            fixed3 a = tex2D(_MainTex, IN.colA).rgb;
            fixed3 b = tex2D(_MainTex, IN.colB).rgb;
            fixed3 c = lerp(a, b, d.g) * (d.r * 2.0);
            o.Albedo = c;
            o.Metallic = 0;
            o.Smoothness = saturate(d.b * _GlossScale);
            o.Emission = c * d.a * _GlowScale;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
