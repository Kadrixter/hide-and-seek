// Low snow clouds over the lobby drift track (TrackSnow): a wide shallow cap of a mesh (high over the pad, sinking
// towards the horizon) with a cloud density from three octaves of the tiling snow noise, drifting with the wind.
// Dark night cloud with gaps (the stars and the moon show through), its underside lit by the floodlights over the
// pad (a warm glow that falls off away from it), a silver edge where it passes the moon; far away it melts into
// the horizon haze, and it fades out before the camera's far plane (no hard edge in a short-range camera).
Shader "HideAndSeek/SnowClouds"
{
    Properties
    {
        _Glow ("Floodlight glow colour", Color) = (0.11, 0.085, 0.06, 1)
        _Base ("Cloud colour", Color) = (0.026, 0.028, 0.034, 1)
        _Haze ("Horizon haze", Color) = (0.03, 0.028, 0.03, 1)
        _Cover ("Coverage (density threshold, softness)", Vector) = (0.3, 0.3, 0.93, 0)
        _GlowArea ("Glow centre xz, 1/radius xz", Vector) = (-222, 2.25, 0.0042, 0.006)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-60" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _HnsSnowNoise;
            float4 _HnsSnowCloudOffset, _HnsSnowMoonDir;
            float _HnsSnowFall;
            half4 _Glow, _Base, _Haze;
            float4 _Cover, _GlowArea;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityWorldToClipPos(o.wp);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float2 q = i.wp.xz + _HnsSnowCloudOffset.xy;
                float n1 = tex2D(_HnsSnowNoise, q / 620.0).r;
                float n2 = tex2D(_HnsSnowNoise, q / 230.0 + 0.31 + _HnsSnowCloudOffset.zw).g;
                float n3 = tex2D(_HnsSnowNoise, q / 70.0 + 0.77).b;
                float d = n1 * 0.58 + n2 * 0.3 + n3 * 0.12;
                float c = smoothstep(_Cover.x, _Cover.x + _Cover.y, d);

                float3 v = i.wp - _WorldSpaceCameraPos;
                float dist = length(v);
                float3 vd = v / dist;
                // underside glow of the floodlit pad
                float2 g = (i.wp.xz - _GlowArea.xy) * _GlowArea.zw;
                float glow = saturate(1 - dot(g, g));
                glow *= glow;
                // the floodlights light the underside; seen from above (looking down) the tops are grey in the moonlight
                float under = saturate(vd.y * 8 + 0.5);
                half3 col = _Base.rgb * (0.7 + 0.6 * c) + _Glow.rgb * glow * (0.45 + 0.55 * c) * under
                          + half3(0.05, 0.055, 0.068) * (0.6 + 0.6 * c) * (1 - under);
                // moon: a silver edge on the thin parts near it
                float m = pow(saturate(dot(vd, _HnsSnowMoonDir.xyz)), 60);
                col += half3(0.33, 0.35, 0.4) * m * saturate(1 - c) * 3 * saturate(c * 4);
                // haze far away
                float far = saturate(dist / 950);
                col = lerp(col, _Haze.rgb, far * far);
                float a = c * _Cover.z;
                a *= 1 - smoothstep(_ProjectionParams.z * 0.75, _ProjectionParams.z * 0.97, dist);
                return half4(col, a * _HnsSnowFall);
            }
            ENDCG
        }
    }
}
