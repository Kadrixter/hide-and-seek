// Falling snow over the lobby drift track (TrackSnow). One static mesh per depth layer: every quad is a flake with
// a random seed position in a unit box (vertex.xyz) and per-flake randoms (uv1). The vertex shader moves the seed by
// the integrated wind + fall offset (C#, gusts included) and a flutter, wraps it into a box round the camera that
// renders it (any camera: player, kart chase cam, cut-scenes, mirror), so the flakes stay put in the world (no
// pop-in or a wall of flakes at speed); they fade in near the camera and out at the box edge. Flakes under a deck,
// in the tunnel or indoors are dropped (cover map: SnowCover), and none above the cloud base. Lit per vertex by
// the track's floodlights / lamps and the players' flashlights (light list from C#), plus a dim night ambient;
// streaked along the camera-relative motion (a short exposure) and dimmed by the streak length.
Shader "HideAndSeek/SnowFlakes"
{
    Properties
    {
        _Box ("Box size (m), centre above the camera", Vector) = (12, 10, 12, 0)
        _Size ("Flake radius min, max (m); near fade from, to", Vector) = (0.006, 0.014, 0.25, 0.6)
        _Alpha ("Opacity", Float) = 0.85
        _Speed ("Offset scale min, max", Vector) = (0.8, 1.2, 0, 0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+60" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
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
            #pragma target 3.5
            #include "UnityCG.cginc"

            float4 _Box, _Size, _Speed;
            float _Alpha;
            sampler2D _HnsSnowCover;
            float4 _HnsSnowCoverRect, _HnsSnowIndoor, _HnsSnowOffset, _HnsSnowVel, _HnsSnowCamVel, _HnsSnowAmbient;
            float4 _HnsSnowLightPos[32], _HnsSnowLightDir[32], _HnsSnowLightCol[32];
            float _HnsSnowLightCount, _HnsSnowCloudBase, _HnsSnowFall;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 rnd : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 col : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 box = _Box.xyz;
                float k = lerp(_Speed.x, _Speed.y, v.rnd.x);
                float t = _Time.y;
                float ph = v.rnd.y * 6.2831;
                float3 off = _HnsSnowOffset.xyz * k;
                off.x += sin(t * (0.9 + v.rnd.z) + ph) * 0.22;
                off.z += cos(t * (0.7 + v.rnd.w) + ph * 1.7) * 0.22;
                float3 cam = _WorldSpaceCameraPos;
                float3 ctr = cam + float3(0, _Box.w, 0); // the box sits a little higher: less of it under the ground
                float3 p = v.vertex.xyz * box + off;
                p = ctr + (frac((p - ctr) / box + 0.5) - 0.5) * box;

                float3 e = p - ctr;
                float dist = length(p - cam);
                float a = smoothstep(_Size.z, _Size.w, dist) * (1 - smoothstep(0.36, 0.5, max(abs(e.x) / box.x, max(abs(e.y) / box.y, abs(e.z) / box.z))));
                a *= _Alpha * _HnsSnowFall;
                // covered / indoors / above the clouds
                float2 cuv = (p.xz - _HnsSnowCoverRect.xy) * _HnsSnowCoverRect.zw;
                float top = tex2Dlod(_HnsSnowCover, float4(cuv, 0, 0)).r;
                bool indoor = p.x > _HnsSnowIndoor.x && (p.y < _HnsSnowIndoor.y || p.x > _HnsSnowIndoor.z);
                if (indoor || p.y < top - 0.05 || p.y > _HnsSnowCloudBase || p.y < -0.2) a = 0;
                a *= 1 - smoothstep(_HnsSnowCloudBase - 25, _HnsSnowCloudBase, p.y);

                // light
                float3 L = _HnsSnowAmbient.rgb;
                int n = (int)_HnsSnowLightCount;
                for (int i = 0; i < n; i++)
                {
                    float3 lv = _HnsSnowLightPos[i].xyz - p;
                    float d2 = dot(lv, lv) * _HnsSnowLightPos[i].w; // (distance / range)^2
                    float att = saturate(1 - d2) / (1 + 25 * d2);
                    float cs = dot(-lv * rsqrt(max(dot(lv, lv), 1e-4)), _HnsSnowLightDir[i].xyz);
                    float spot = saturate((cs - _HnsSnowLightDir[i].w) / max(_HnsSnowLightCol[i].w - _HnsSnowLightDir[i].w, 1e-3));
                    L += _HnsSnowLightCol[i].rgb * att * spot * spot;
                }
                L = min(L * 1.6, 2.2);

                // streak along the camera-relative motion, about 1/120 s
                float size = lerp(_Size.x, _Size.y, v.rnd.w * v.rnd.w);
                float3 rel = _HnsSnowVel.xyz * k - _HnsSnowCamVel.xyz;
                float3 vv = mul((float3x3)UNITY_MATRIX_V, rel);
                float2 sv = vv.xy * 0.0083;
                float sl = length(sv);
                float2 ax = sl > 1e-5 ? sv / sl : float2(0, 1);
                float2 ay = float2(-ax.y, ax.x);
                float4 vp = mul(UNITY_MATRIX_V, float4(p, 1));
                vp.xy += ay * v.uv.x * size + ax * v.uv.y * (size + sl * 0.5);
                a *= size / (size + sl * 0.5);
                o.pos = a > 0.001 ? mul(UNITY_MATRIX_P, vp) : float4(0, 0, -10, 1);
                o.uv = v.uv;
                o.col = half4(L * a, a * 0.5);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv);
                half f = saturate(1 - r);
                f = f * f * (3 - 2 * f);
                return i.col * f;
            }
            ENDCG
        }
    }
}
