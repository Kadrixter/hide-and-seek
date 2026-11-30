// Fireplace flame card (additive): tongues of fire from domain-warped scrolling noise, a white-yellow core going
// orange and dark red at the tips, licking up from a bright base. _Level 0..1 = on / off fade + flicker (set by
// LobbyFireplace), _Seed decorrelates the cards, _Tall stretches the tongues.
Shader "HideAndSeek/Fire"
{
    Properties
    {
        _Level ("Level", Float) = 1
        _Seed ("Seed", Float) = 0
        _Speed ("Speed", Float) = 1
        _Tall ("Tall", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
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

            float _Level, _Seed, _Speed, _Tall;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash12(i), hash12(i + float2(1, 0)), f.x), lerp(hash12(i + float2(0, 1)), hash12(i + float2(1, 1)), f.x), f.y);
            }
            float fbm(float2 p)
            {
                float s = 0.0, a = 0.5;
                for (int i = 0; i < 4; i++) { s += a * noise(p); p = p * 2.07 + float2(13.1, 7.7); a *= 0.5; }
                return s / 0.9375;
            }

            float3 Ramp(float k)
            {
                float3 c = lerp(float3(0.0, 0.0, 0.0), float3(0.55, 0.06, 0.0), saturate(k * 4.0));
                c = lerp(c, float3(1.0, 0.32, 0.03), saturate(k * 4.0 - 1.0));
                c = lerp(c, float3(1.0, 0.68, 0.18), saturate(k * 4.0 - 2.0));
                c = lerp(c, float3(1.25, 1.1, 0.75), saturate(k * 4.0 - 3.0));
                return c;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _Time.y * _Speed + _Seed * 17.0;
                float h = uv.y / max(_Tall, 0.2);

                // sideways sway growing with height, then turbulent tongues scrolling up
                float sway = (fbm(float2(uv.y * 1.5 - t * 0.6, _Seed * 3.1)) - 0.5) * 0.35 * uv.y;
                float2 w = float2(uv.x + sway, uv.y);
                float n1 = fbm(float2(w.x * 3.2 + _Seed, w.y * 2.2 - t * 1.9));
                float n2 = fbm(float2(w.x * 7.0 - _Seed, w.y * 5.0 - t * 3.1));
                float dx = abs(w.x - 0.5) * 2.0;

                // body: wide hot base narrowing upwards, broken into tongues by the noise
                float body = (1.0 - dx * (0.75 + h * 0.9)) - h * 1.05 + (n1 - 0.5) * 1.1 + (n2 - 0.5) * 0.45;
                float k = saturate(body * 1.35);
                k *= smoothstep(0.0, 0.08, uv.y) * smoothstep(1.0, 0.75, uv.y);   // soft at the card edges
                k *= smoothstep(1.0, 0.82, dx);
                float3 col = Ramp(k) * k * 1.6;
                col += float3(1.0, 0.35, 0.05) * pow(saturate(1.0 - uv.y * 3.0), 2.0) * 0.25 * smoothstep(1.0, 0.4, dx); // glow at the logs
                return fixed4(col * _Level, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
