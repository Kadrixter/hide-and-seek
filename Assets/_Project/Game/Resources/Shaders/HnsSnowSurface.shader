// Snow on the lobby drift track (TrackSnow): the Standard look of the track's materials (albedo, normal + detail
// normal, metallic / smoothness map or values, emission; the same property names, so a Standard material just
// switches shader) with a snow layer blended in by the geometric normal (tops and gentle slopes, a little plastered
// on the windward side), broken up by a world-space noise. Nothing settles under a viaduct / helix level / the tunnel
// roof or indoors (cover map: SnowCover). On the circuit's road the snow is lighter: dusted, rutted where the karts
// drive, piled along the edges (|lateral| from the cover map). No vertex changes: the surfaces stay where they are.
Shader "HideAndSeek/SnowSurface"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal scale", Float) = 1
        _MetallicGlossMap ("Metallic (R) smoothness (A)", 2D) = "white" {}
        _GlossMapScale ("Smoothness scale", Range(0,1)) = 1
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0
        _EmissionColor ("Emission", Color) = (0,0,0,1)
        _DetailAlbedoMap ("Detail UV", 2D) = "grey" {}
        _DetailNormalMap ("Detail normal", 2D) = "bump" {}
        _DetailNormalMapScale ("Detail normal scale", Float) = 0
        _UseGlossMap ("Gloss map used", Float) = 0
        _UseEmission ("Emission used", Float) = 0
        _SnowMul ("Snow amount", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows exclude_path:deferred exclude_path:prepass nolightmap nodynlightmap nodirlightmap nometa
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"

        sampler2D _MainTex, _BumpMap, _MetallicGlossMap, _DetailNormalMap;
        sampler2D _HnsSnowCover, _HnsSnowNoise;
        float4 _HnsSnowCoverRect, _HnsSnowIndoor, _HnsSnowParams, _HnsSnowGate;
        fixed4 _Color, _EmissionColor;
        half _BumpScale, _GlossMapScale, _Glossiness, _Metallic, _DetailNormalMapScale, _UseGlossMap, _UseEmission, _SnowMul;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_DetailAlbedoMap;
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        // 1 = covered (indoors / under a deck), and the road's |lateral| (99 = no road) where this point is its top.
        // One tap, the same in every pass; the noise jitters it (+-0.6 m) so the edge under a deck is ragged, not ruled.
        float Covered(float3 p, half2 jit, out float lat)
        {
            // 3 cm past the line: the outer face of the garage wall lies exactly on it, and a test right on a face
            // flips from pixel to pixel (shimmering stripes on the wall by the karts).
            float indoor = (p.x > _HnsSnowIndoor.x + 0.03 && (p.y < _HnsSnowIndoor.y || p.x > _HnsSnowIndoor.z)) ? 1 : 0;
            float2 uv = (p.xz + (jit - 0.5) * 1.2 - _HnsSnowCoverRect.xy) * _HnsSnowCoverRect.zw;
            float2 c = tex2D(_HnsSnowCover, uv).rg;
            lat = abs(p.y - c.r) < 0.6 ? c.g : 99;
            return max(indoor, saturate((c.r - p.y - 0.3) * 4));
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            half3 n = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            // (uniform branches: materials without a detail / gloss map skip those reads)
            float2 duv = IN.uv_DetailAlbedoMap, dx = ddx(duv), dy = ddy(duv), mx = ddx(IN.uv_MainTex), my = ddy(IN.uv_MainTex);
            [branch] if (_DetailNormalMapScale > 0.001)
                n = BlendNormals(n, UnpackScaleNormal(tex2Dgrad(_DetailNormalMap, duv, dx, dy), _DetailNormalMapScale));
            half metal = _Metallic, gloss = _Glossiness;
            [branch] if (_UseGlossMap > 0.5)
            {
                half4 mg = tex2Dgrad(_MetallicGlossMap, IN.uv_MainTex, mx, my);
                metal = mg.r;
                gloss = mg.a * _GlossMapScale;
            }

            float3 p = IN.worldPos;
            float3 wn = normalize(WorldNormalVector(IN, float3(0, 0, 1)));
            // world noise: big drifts, small grain. Read across the face it lies on: on a wall p.xz only changes
            // along it, which drew the noise as vertical streaks from top to bottom.
            float2 nq = abs(wn.y) > 0.6 ? p.xz : (abs(wn.x) > abs(wn.z) ? p.zy : p.xy);
            half4 nz = tex2D(_HnsSnowNoise, nq * 0.045);
            float lat;
            float cov = Covered(p, nz.ga, lat);
            half grain = nz.r * 0.6 + nz.b * 0.4; // one noise read: drifts (R), ~0.7 m grain (B)

            float up = saturate((wn.y - 0.3) / 0.5);
            float2 wdir = _HnsSnowParams.yz;
            float side = saturate(dot(wn.xz, -wdir)) * (1 - abs(wn.y)) * 0.55;
            float amount = _HnsSnowParams.x * _SnowMul;

            // the circuit's road: dust, two kart lanes worn through, piles at the edges
            if (lat < 20)
            {
                float l = lat + (nz.b - 0.5) * 0.9;
                float r1 = (l - 1.1) / 0.45, r2 = (l - 3.4) / 0.5;
                float lanes = 1 - 0.8 * (exp(-r1 * r1) + exp(-r2 * r2));
                float edge = smoothstep(5.3, 7.0, lat);
                amount *= lerp(0.42 * lanes, 1.0, edge);
            }
            // the paddock path from the gate to the karts: trodden
            float2 g = p.xz - _HnsSnowGate.xz;
            float trod = exp(-dot(g * float2(0.09, 0.14), g * float2(0.09, 0.14)));
            amount *= 1 - 0.45 * trod;

            float s = max(up, side) * amount * (1 - cov);
            s = saturate((s * (0.65 + 0.7 * grain) - 0.18) * 2.2);

            half3 snowCol = half3(0.6, 0.63, 0.68) * (0.9 + 0.1 * nz.a);
            o.Albedo = lerp(c.rgb, snowCol, s);
            o.Normal = normalize(lerp(n, half3(0, 0, 1), s * 0.85));
            o.Metallic = metal * (1 - s);
            o.Smoothness = lerp(gloss, 0.32, s);
            o.Emission = _EmissionColor.rgb * _UseEmission * (1 - 0.6 * s);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Legacy Shaders/VertexLit"
}
