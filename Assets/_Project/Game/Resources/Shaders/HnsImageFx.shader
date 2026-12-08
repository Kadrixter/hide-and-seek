// Image effects of the "Efekty obrazu" page (GfxPost, the last pass to the screen, after FXAA / SMAA): sharpening,
// exposure, tone mapping of the highlights, vignette and film grain in one pass; each part is skipped when its
// strength is zero. The tone mapping leaves everything below the knee untouched (the maps are meant to be dark) and
// only rolls the brighter values off towards white, keeping the hue.
Shader "Hidden/HnsImageFx"
{
    Properties
    {
        _MainTex ("", 2D) = "black" {}
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "HnsLook.cginc"

            // x = exposure multiplier, y = tone mapping on, z = sharpening amount, w = grain amount
            float4 _Fx;
            // x = vignette strength (0 = off), y = radius where the darkening starts
            float4 _Vignette;

            #define KNEE 0.6

            // Identity below KNEE, then a Reinhard shoulder that reaches 1 only at infinity; driven by the brightest
            // channel so the colour keeps its hue.
            inline float3 Shoulder(float3 c)
            {
                float m = max(c.r, max(c.g, c.b));
                if (m <= KNEE) return c;
                float t = (m - KNEE) / (1 - KNEE);
                float mapped = KNEE + (1 - KNEE) * t / (1 + t);
                return c * (mapped / m);
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float4 mid = tex2D(_MainTex, uv);
                float3 c = HnsSafe3(mid.rgb);

                if (_Fx.z > 0)
                {
                    // Unsharp mask on the 4 neighbours, clamped to their range (no bright / dark halos).
                    float2 t = _MainTex_TexelSize.xy;
                    float3 a = LookTap(uv + float2(t.x, 0)), b = LookTap(uv - float2(t.x, 0));
                    float3 d = LookTap(uv + float2(0, t.y)), e = LookTap(uv - float2(0, t.y));
                    float3 lo = min(min(a, b), min(d, e)), hi = max(max(a, b), max(d, e));
                    float3 sharp = c + (c - (a + b + d + e) * 0.25) * _Fx.z;
                    c = clamp(sharp, min(lo, c), max(hi, c));
                }

                c *= _Fx.x;
                if (_Fx.y > 0.5) c = Shoulder(c);

                if (_Vignette.x > 0 || _Fx.w > 0)
                {
                    float3 g = LookToGamma(c);
                    if (_Vignette.x > 0) g *= LookVignette(uv, _Vignette.x, _Vignette.y);
                    if (_Fx.w > 0) g += LookGrain(uv) * _Fx.w * (0.35 + 0.65 * saturate(LookLuma(g) * 3));
                    c = LookToLinear(g);
                }
                return float4(c, mid.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
