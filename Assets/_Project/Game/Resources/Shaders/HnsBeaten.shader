// Beaten up and running on adrenaline (BeatenVision): slight blur growing to the edges, a pulsing vignette and
// blood creeping in from the corners of the screen.
Shader "Hidden/HideAndSeek/Beaten"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "HnsSafe.cginc"
            sampler2D _MainTex;
            float _Amount;   // 0..1
            float _Aspect;
            float _Pulse;    // heartbeat 0..1

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            fixed3 Soft(float2 uv, float2 r)
            {
                fixed3 c = HnsSafe3(tex2D(_MainTex, uv).rgb) * 0.36;
                c += HnsSafe3(tex2D(_MainTex, uv + float2( r.x,  0.38 * r.y)).rgb) * 0.16;
                c += HnsSafe3(tex2D(_MainTex, uv + float2(-r.x, -0.38 * r.y)).rgb) * 0.16;
                c += HnsSafe3(tex2D(_MainTex, uv + float2(-0.38 * r.x,  r.y)).rgb) * 0.16;
                c += HnsSafe3(tex2D(_MainTex, uv + float2( 0.38 * r.x, -r.y)).rgb) * 0.16;
                return c;
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float2 d = uv - 0.5;
                float r2 = dot(d, d) * 2.0;                 // 0 centre .. 1 corners
                // Blur: light in the middle, clear towards the edges.
                float br = _Amount * (0.0012 + 0.0075 * r2);
                fixed3 c = Soft(uv, float2(br, br * _Aspect));
                // Vignette beating with the heart.
                c *= 1.0 - _Amount * (0.16 + 0.1 * _Pulse) * saturate(r2 * 1.25);
                // Blood in the corners: a ragged edge of splatter growing inwards.
                float2 q = d * float2(_Aspect, 1.0);
                float n = Noise(q * 7.0) * 0.6 + Noise(q * 19.0 + 3.7) * 0.3 + Noise(q * 47.0 + 9.1) * 0.1;
                float corner = abs(d.x) * abs(d.y) * 4.0;  // 0 on the axes .. 1 in the corners
                float blood = smoothstep(0.52, 0.95, corner * 0.9 + r2 * 0.22 + (n - 0.5) * 0.34) * _Amount;
                fixed3 red = fixed3(0.36, 0.015, 0.012) * (0.55 + 0.45 * n);
                c = lerp(c, red, saturate(blood * 0.62));
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
