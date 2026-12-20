Shader "Custom/Longjian_BlueCloudDome"
{
    Properties
    {
        _ZenithCol   ("Zenith Deep Blue", Color) = (0.05, 0.14, 0.32, 1.0)
        _MidCol      ("Mid Cloud Blue", Color) = (0.18, 0.44, 0.74, 1.0)
        _HorizonCol  ("Horizon Bright Cyan Mist", Color) = (0.62, 0.85, 1.00, 1.0)
        _CloudCol    ("Billowing Cloud Highlight", Color) = (0.78, 0.92, 1.00, 1.0)
        _FloorCol    ("Lower Cloud Depth", Color) = (0.05, 0.13, 0.27, 1.0)
        _ScrollSpeed ("Cloud Drift Speed", Range(0.0, 2.0)) = 0.28
        _DomeAlpha   ("Dimension Opacity", Range(0.0, 1.0)) = 1.0
        _BreakFlash  ("Dimension Break Flash", Range(0.0, 2.0)) = 0.0
    }
    SubShader
    {
        Tags { "Queue"="Geometry+100" "RenderType"="Transparent" "IgnoreProjector"="True" "ForceNoShadowCasting"="True" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            fixed4 _ZenithCol;
            fixed4 _MidCol;
            fixed4 _HorizonCol;
            fixed4 _CloudCol;
            fixed4 _FloorCol;
            float _ScrollSpeed;
            float _DomeAlpha;
            float _BreakFlash;

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos      : SV_POSITION;
                float3 localDir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.52;
                float2x2 rot = float2x2(0.80, 0.60, -0.60, 0.80);
                for (int k = 0; k < 4; k++)
                {
                    v += amp * vnoise(p);
                    p = mul(rot, p) * 2.03 + float2(7.1, 3.7);
                    amp *= 0.5;
                }
                return v;
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.localDir = normalize(v.vertex.xyz);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (_DomeAlpha <= 0.004) discard;

                float3 dir = normalize(i.localDir);
                float y = dir.y; // -1..+1
                float angle = atan2(dir.x, dir.z); // -pi..pi
                float u = angle / 6.2831853 + 0.5;

                // Seamless cylindrical UV for billowing anime transformation cloud bands
                float t = _Time.y * _ScrollSpeed;
                float2 uv1 = float2(u * 6.0 + t * 0.35, y * 3.4 - t * 0.10);
                float2 uv2 = float2(u * 11.0 - t * 0.55, y * 5.2 + t * 0.14);

                // Avoid seam at u=0/1 by blending via trig coordinates
                float2 ring1 = float2(cos(angle) * 2.4, sin(angle) * 2.4);
                float c1 = fbm(ring1 + float2(t * 0.42, y * 3.2));
                float c2 = fbm(ring1 * 1.9 + float2(-t * 0.65, y * 5.6 + 4.1));
                float clouds = saturate(c1 * 0.65 + c2 * 0.45);

                // Vertical anime sky gradient: deep blue top -> bright misty horizon -> dark indigo lower sea of clouds
                float upMask = saturate(y * 1.45);
                float downMask = saturate(-y * 1.65);
                float horizonGlow = exp(-abs(y + 0.04) * 4.2);

                fixed3 col = lerp(_MidCol.rgb, _ZenithCol.rgb, smoothstep(0.08, 0.85, upMask));
                col = lerp(col, _FloorCol.rgb, smoothstep(0.05, 0.78, downMask));
                col = lerp(col, _HorizonCol.rgb, horizonGlow * 0.72);

                // Billowing bright cloud puffs clustered above & below horizon (matching 43453647271 anime sea of clouds!)
                float cloudBand = smoothstep(-0.65, -0.05, y) * (1.0 - smoothstep(0.35, 0.92, y));
                float cloudPuff = smoothstep(0.34, 0.78, clouds) * (0.45 + 0.55 * cloudBand);
                col = lerp(col, _CloudCol.rgb, cloudPuff * 0.78);

                // Subtle soft radial energy rays shimmering in the upper horizon
                float rays = pow(saturate(0.5 + 0.5 * sin(angle * 10.0 + t * 1.6) * sin(angle * 6.0 - t * 1.1)), 3.0);
                col += _HorizonCol.rgb * rays * horizonGlow * 0.24;

                // Soft circular twinkling starlight motes in upper sky (zero blocky UV rectangles!)
                float2 starGrid = float2(u * 64.0, (y + 1.0) * 32.0);
                float2 starCell = floor(starGrid);
                float2 starLocal = frac(starGrid);
                float starRand = hash21(starCell);
                float2 starCenter = float2(0.25 + 0.5 * hash21(starCell + 17.3), 0.25 + 0.5 * hash21(starCell + 41.7));
                float starDist = length(starLocal - starCenter);
                float starDot = smoothstep(0.11, 0.015, starDist) * step(0.92, starRand);
                float star = starDot * (0.55 + 0.45 * sin(_Time.y * 4.5 + starRand * 62.8)) * smoothstep(0.05, 0.65, y);
                col += float3(0.78, 0.94, 1.0) * star * 0.85;

                // Shatter/break white-cyan energy flash when breaking back to real VRChat world!
                float crackNoise = fbm(ring1 * 4.5 + float2(y * 8.0, 1.7));
                float breakEdge = smoothstep(0.35, 0.72, crackNoise);
                col += float3(0.70, 0.92, 1.0) * _BreakFlash * (0.55 + 0.85 * breakEdge);

                // Dissolve smoothly using noise during final break-out
                float dissolveMask = lerp(1.0, smoothstep(1.0 - _DomeAlpha, 1.0 - _DomeAlpha + 0.22, crackNoise + 0.15), step(0.01, _BreakFlash));
                float finalAlpha = saturate(_DomeAlpha * dissolveMask);

                return fixed4(col, finalAlpha);
            }
            ENDCG
        }
    }
    FallBack Off
}
