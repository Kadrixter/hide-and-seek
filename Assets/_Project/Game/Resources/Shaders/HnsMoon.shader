// The moon over the lobby drift track: a quad turned to the camera in the vertex shader (object scale = quad size),
// drawn over the painted sky dome. Waxing gibbous disc with maria, craters (bowl + lit rim, shaded by the sun
// direction), a ray crater, Lommel-Seeliger lighting with a soft terminator, a faint night side, and a halo.
// Premultiplied output: the disc covers the stars behind it, the halo adds light. Never fogged.
Shader "HideAndSeek/Moon"
{
    Properties
    {
        _SunDir ("Sun on the moon (moon frame)", Vector) = (0.66, 0.16, 0.73, 0)
        _DiscFrac ("Disc radius / half quad", Float) = 0.25
    }
    SubShader
    {
        Tags { "Queue"="Geometry-5" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Lighting Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _SunDir;
            float _DiscFrac;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 centre = UnityObjectToViewPos(float3(0, 0, 0));
                float sx = length(unity_ObjectToWorld._m00_m10_m20);
                float3 vp = centre + float3(v.vertex.x * sx, v.vertex.y * sx, 0);
                o.pos = mul(UNITY_MATRIX_P, float4(vp, 1));
                o.uv = v.vertex.xy * 2.0; // -1..1 over the quad
                return o;
            }

            float hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }
            float3 hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }
            float vnoise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash13(i), b = hash13(i + float3(1, 0, 0)), c = hash13(i + float3(0, 1, 0)), d = hash13(i + float3(1, 1, 0));
                float e = hash13(i + float3(0, 0, 1)), g = hash13(i + float3(1, 0, 1)), h = hash13(i + float3(0, 1, 1)), k = hash13(i + float3(1, 1, 1));
                return lerp(lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y), lerp(lerp(e, g, f.x), lerp(h, k, f.x), f.y), f.z);
            }
            float fbm(float3 p, int oct)
            {
                float s = 0.0, a = 0.5, n = 0.0;
                for (int i = 0; i < 6; i++)
                {
                    if (i >= oct) break;
                    s += a * vnoise(p);
                    n += a;
                    p = p * 2.03 + float3(17.1, 5.3, 9.7);
                    a *= 0.5;
                }
                return s / n;
            }

            float2 Craters(float3 n, float k, float seed, float3 sunT, float amount)
            {
                float3 p = n * k + seed;
                float3 c = floor(p);
                float3 h = hash33(c);
                if (hash13(c + 2.9) > amount) return float2(1, 0);
                float3 ctr = c + 0.4 + 0.2 * h;
                float rr = 0.12 + 0.18 * hash13(c + 5.5);
                float3 off = (p - ctr) / rr;
                float dd = length(off);
                if (dd > 1.35) return float2(1, 0);
                float3 dir = off / max(dd, 1e-4);
                float facing = dot(dir, sunT);
                float bowl = 1.0 - smoothstep(0.0, 0.95, dd);
                float rim = exp(-pow((dd - 1.0) / 0.13, 2.0));
                return float2(1.0 - 0.18 * bowl, rim * (0.05 + 0.07 * facing) - bowl * 0.1 * facing);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv / _DiscFrac;          // 1 = edge of the disc
                float r = length(uv);
                float aa = max(fwidth(r), 1e-4) * 0.9;
                float disc = 1.0 - smoothstep(1.0 - aa, 1.0 + aa, r);

                float3 col = 0;
                if (disc > 0.0)
                {
                    float2 uc = r > 0.999 ? uv / r * 0.999 : uv;
                    float3 n = float3(uc, sqrt(saturate(1.0 - dot(uc, uc))));
                    float3 L = normalize(_SunDir.xyz);
                    float3 sunT = normalize(L - n * dot(L, n) + 1e-4);

                    float maria = smoothstep(0.47, 0.6, fbm(n * 1.6 + float3(3.1, 7.2, 1.3), 4));
                    float fine = fbm(n * 9.0 + 11.0, 4);
                    float alb = 0.68 - 0.32 * maria + 0.12 * (fine - 0.5) - 0.08 * maria * (fbm(n * 4.0 + 2.0, 3) - 0.5);
                    float2 c1 = Craters(n, 5.0, 1.7, sunT, 0.4);
                    float2 c2 = Craters(n, 11.0, 9.3, sunT, 0.38);
                    float2 c3 = Craters(n, 23.0, 4.1, sunT, 0.35);
                    float hl = 1.0 - maria * 0.6;
                    alb = alb * lerp(1.0, c1.x * c2.x * c3.x, hl) + (c1.y * 0.8 + c2.y * 0.55 + c3.y * 0.3) * hl;

                    float3 ty = normalize(float3(-0.18, -0.62, 0.76));
                    float3 rel = n - ty * dot(n, ty);
                    float rd = length(n - ty);
                    float ang = atan2(dot(rel, normalize(cross(ty, float3(0, 0, 1)))), dot(rel, float3(0, 0, 1)));
                    float rays = pow(saturate(fbm(float3(ang * 6.0, 0.0, 1.3), 3) * 1.6 - 0.55), 1.5);
                    alb += rays * 0.14 * exp(-rd / 0.45) * smoothstep(0.03, 0.08, rd);
                    alb += 0.1 * exp(-pow(rd / 0.035, 2.0));

                    float mu0 = dot(n, L), mu = n.z;
                    float ls = mu0 > 0.0 ? 2.0 * mu0 / (mu0 + mu + 1e-3) : 0.0;
                    float term = smoothstep(-0.03, 0.09, mu0);
                    float lit = saturate(ls * 0.55 + saturate(mu0) * 0.45) * term;
                    float limb = lerp(0.9, 1.0, n.z);
                    col = alb * limb * (float3(1.0, 0.97, 0.9) * 1.1 * lit + float3(0.55, 0.65, 0.85) * 0.03 * (1.0 - term));
                    col *= disc;
                }

                // halo outside (and a little over) the disc
                float rOut = max(r - 1.0, 0.0);
                float halo = 0.22 * exp(-rOut / 0.3) + 0.05 * exp(-rOut / 0.7);
                halo *= 1.0 - smoothstep(1.2, 1.0 / _DiscFrac, r);  // gone well before the quad edge
                col += float3(0.62, 0.66, 0.78) * halo * (1.0 - disc * 0.7);
                return fixed4(col, disc);
            }
            ENDCG
        }
    }
    Fallback Off
}
