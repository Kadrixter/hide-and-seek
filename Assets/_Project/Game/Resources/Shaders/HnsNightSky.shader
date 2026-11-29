// Night sky of the lobby drift track, computed per pixel from the view direction (sharp at any resolution, no
// texture): a gradient with a warm light-pollution glow on the horizon, the Milky Way, two layers of point stars
// (anti-aliased by the pixel's angular size, colour temperature, twinkle, faded towards the horizon), thin drifting
// clouds lit by the moon, and the moon: a waxing gibbous disc with maria, craters (bowl + lit rim, shaded by the sun
// direction), a ray crater, Lommel-Seeliger lighting with a soft terminator, earthshine on the dark part, and a halo.
// Drawn after the opaque geometry (only visible pixels pay), never fogged.
Shader "HideAndSeek/NightSky"
{
    Properties
    {
        _MoonDir ("Moon direction (world)", Vector) = (-0.85, 0.42, -0.31, 0)
        _MoonSize ("Moon angular radius (rad)", Float) = 0.045
        _SunDir ("Sun on the moon (moon frame)", Vector) = (0.66, 0.16, 0.73, 0)
        _Exposure ("Exposure", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest+40" "RenderType"="Background" "IgnoreProjector"="True" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Lighting Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            float4 _MoonDir, _SunDir;
            float _MoonSize, _Exposure;

            struct v2f { float4 pos : SV_POSITION; float3 wpos : TEXCOORD0; float4 scr : TEXCOORD1; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.scr = ComputeScreenPos(o.pos);
                return o;
            }

            // ------------------------------------------------------------ hashes / noise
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

            // ------------------------------------------------------------ stars
            // One star per 3D cell of (d * scale), projected onto the sphere and owned by the cell its projection
            // falls in (no duplicates, no gaps). The 2x2x2 cells round the pixel are searched, so a glow is never cut
            // by a cell edge. px = angular size of a pixel.
            float3 StarCell(float3 d, float3 c, float scale, float keep, float px, float seed, float bright, float t)
            {
                if (hash13(c + 7.7) > keep) return 0;
                float3 h = hash33(c);
                float3 sd = normalize(c + h - seed);
                if (any(floor(sd * scale + seed) != c)) return 0;

                float mag = pow(hash13(c + 3.1), 5.0);                 // most stars faint, a few bright
                float b = bright * (0.05 + 1.7 * mag);
                float dist = length(d - sd);
                float sig = px * (0.55 + 0.6 * mag);
                float core = exp(-dist * dist / (2.0 * sig * sig));
                float halo = exp(-dist / (px * 3.5)) * 0.06 * mag;   // only bright ones bloom a little
                float tw = 0.5 + 0.5 * sin(t * (1.5 + 4.0 * h.x) + h.y * 40.0);
                b *= 1.0 - 0.45 * tw * saturate(1.2 - d.y * 2.0);    // twinkle, stronger low in the sky
                float temp = hash13(c + 11.3);
                float3 col = temp < 0.18 ? float3(0.72, 0.82, 1.18) : temp > 0.86 ? float3(1.2, 0.88, 0.62) : temp > 0.7 ? float3(1.08, 1.0, 0.86) : float3(1, 1, 1);
                return col * b * (core + halo);
            }

            float3 StarLayer(float3 d, float scale, float keep, float px, float seed, float bright, float t)
            {
                float3 base = floor(d * scale + seed - 0.5);
                float3 s = 0;
                for (int k = 0; k < 8; k++)
                    s += StarCell(d, base + float3(k & 1, (k >> 1) & 1, (k >> 2) & 1), scale, keep, px, seed, bright, t);
                return s;
            }

            // ------------------------------------------------------------ moon
            float3 MoonFrameX(float3 m) { return normalize(cross(float3(0, 1, 0), m)); }

            // Crater field on the sphere: darker bowl, bright rim, walls shaded by the sun. Returns (albedo mul, add).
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
                float facing = dot(dir, sunT);                        // + = this side of the crater is towards the sun
                float bowl = 1.0 - smoothstep(0.0, 0.95, dd);
                float rim = exp(-pow((dd - 1.0) / 0.13, 2.0));
                float mul = 1.0 - 0.16 * bowl;
                float add = rim * (0.04 + 0.06 * facing) - bowl * 0.09 * facing; // lit inner wall faces away from the sun
                return float2(mul, add);
            }

            float3 Moon(float3 d, float3 m, out float disc, out float lit)
            {
                disc = 0; lit = 0;
                float3 ax = MoonFrameX(m), ay = cross(m, ax);
                float2 uv = float2(dot(d, ax), dot(d, ay)) / _MoonSize;
                float r = length(uv);
                float aa = max(fwidth(r), 1e-4) * 0.9;
                disc = (1.0 - smoothstep(1.0 - aa, 1.0 + aa, r)) * step(0.0, dot(d, m));
                if (disc <= 0.0) return 0;
                float2 uc = r > 0.999 ? uv / r * 0.999 : uv;
                float3 n = float3(uc, sqrt(saturate(1.0 - dot(uc, uc))));
                float3 L = normalize(_SunDir.xyz);
                float3 sunT = normalize(L - n * dot(L, n) + 1e-4);

                // maria (dark basalt plains) + highland mottling
                float big = fbm(n * 1.6 + float3(3.1, 7.2, 1.3), 4);
                float maria = smoothstep(0.47, 0.6, big);
                float fine = fbm(n * 9.0 + 11.0, 4);
                float alb = 0.68 - 0.34 * maria + 0.12 * (fine - 0.5) - 0.08 * maria * (fbm(n * 4.0 + 2.0, 3) - 0.5);

                float2 c1 = Craters(n, 5.0, 1.7, sunT, 0.3);
                float2 c2 = Craters(n, 11.0, 9.3, sunT, 0.28);
                float2 c3 = Craters(n, 23.0, 4.1, sunT, 0.25);
                float hl = 1.0 - maria * 0.6;                         // fewer craters on the smooth maria
                alb = alb * lerp(1.0, c1.x * c2.x * c3.x, hl) + (c1.y * 0.7 + c2.y * 0.45 + c3.y * 0.25) * hl;

                // ray crater in the southern highlands (Tycho-like)
                float3 ty = normalize(float3(-0.18, -0.62, 0.76));
                float3 rel = n - ty * dot(n, ty);
                float rd = length(n - ty);
                float ang = atan2(dot(rel, normalize(cross(ty, float3(0, 0, 1)))), dot(rel, float3(0, 0, 1)));
                float rays = pow(saturate(fbm(float3(ang * 6.0, 0.0, 1.3), 3) * 1.6 - 0.55), 1.5);
                alb += rays * 0.16 * exp(-rd / 0.45) * smoothstep(0.03, 0.08, rd);
                alb += 0.12 * exp(-pow(rd / 0.035, 2.0));

                // Lommel-Seeliger (the full moon looks flat) mixed with a bit of Lambert, soft terminator
                float mu0 = dot(n, L), mu = n.z;
                float ls = mu0 > 0.0 ? 2.0 * mu0 / (mu0 + mu + 1e-3) : 0.0;
                float term = smoothstep(-0.03, 0.09, mu0);
                lit = saturate(ls * 0.55 + saturate(mu0) * 0.45) * term;
                float3 sunCol = float3(1.0, 0.97, 0.9) * 1.05;
                float3 earth = float3(0.55, 0.65, 0.85) * 0.03;   // earthshine on the night side
                float limb = lerp(0.9, 1.0, n.z);
                return alb * limb * (sunCol * lit + earth * (1.0 - term));
            }

            // ------------------------------------------------------------ sky
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.wpos - _WorldSpaceCameraPos);
                float px = max(length(fwidth(d)) * 0.7, 1e-5);
                float t = _Time.y;
                float3 m = normalize(_MoonDir.xyz);
                float el = d.y;

                // base gradient: warm light pollution low, deep blue overhead, a little brighter round the moon
                float g = saturate(el);
                float3 zen = float3(0.004, 0.0065, 0.019);
                float3 mid = float3(0.011, 0.015, 0.034);
                float3 hor = float3(0.07, 0.054, 0.07);
                float3 col = lerp(mid, zen, smoothstep(0.15, 0.9, g));
                col = lerp(col, hor, exp(-max(el, 0.0) / 0.07) * 0.9);
                col = lerp(col, float3(0.045, 0.037, 0.048), saturate(-el / 0.08));
                float chord = length(d - m);
                float moonUp = smoothstep(-0.05, 0.1, m.y);
                col += float3(0.028, 0.034, 0.05) * exp(-chord / 0.5) * moonUp;

                // Milky Way: a soft band with dust lanes
                float3 mwN = normalize(float3(0.42, 0.38, 0.82));
                float band = exp(-pow(dot(d, mwN) / 0.2, 2.0));
                float cl = fbm(d * 5.0 + 4.0, 5);
                float dust = smoothstep(0.5, 0.68, fbm(d * 11.0 + 9.0, 4));
                float mw = band * smoothstep(0.25, 0.75, cl) * (1.0 - 0.75 * dust * band);
                float lowFade = smoothstep(0.02, 0.3, el);
                col += float3(0.03, 0.032, 0.042) * mw * lowFade;

                // stars (more of them in the Milky Way), dimmed near the moon and low on the horizon
                float3 stars = 0;
                stars += StarLayer(d, 95.0, 0.14 + 0.3 * band, px, 13.7, 0.5, t);
                stars += StarLayer(d, 46.0, 0.26, px, 51.3, 0.85, t);
                stars += StarLayer(d, 19.0, 0.3, px, 87.9, 1.4, t);
                stars *= lowFade * saturate(chord / 0.35);

                // thin clouds drifting slowly, silver near the moon
                float2 cq = d.xz / (el + 0.12);
                float cn = fbm(float3(cq * 0.55 + float2(t * 0.0045, t * 0.002), 3.7), 5);
                float cover = smoothstep(0.56, 0.8, cn) * smoothstep(0.03, 0.22, el) * 0.85;
                float3 cloudCol = float3(0.03, 0.033, 0.045) + float3(0.3, 0.32, 0.38) * exp(-chord / 0.28) * moonUp + hor * 0.25;

                float disc, lit;
                float3 moon = Moon(d, m, disc, lit);
                col = lerp(col + stars, moon * float3(1.0, 0.99, 0.97) + col * 0.1, disc);

                // halo: tight glow + wide aureole (in front of the disc, the atmosphere is)
                float halo = 0.16 * exp(-max(chord - _MoonSize, 0.0) / 0.016) + 0.05 * exp(-chord / 0.12);
                col += float3(0.62, 0.66, 0.78) * halo * moonUp * (1.0 - disc * 0.7);

                col = lerp(col, cloudCol, cover * (1.0 - disc * 0.35));

                col *= _Exposure;
                float2 sp = i.scr.xy / max(i.scr.w, 1e-4) * _ScreenParams.xy;
                col += (hash13(float3(sp, 3.7)) - 0.5) / 255.0; // dither: no banding in the dark gradient
                return fixed4(max(col, 0.0), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
