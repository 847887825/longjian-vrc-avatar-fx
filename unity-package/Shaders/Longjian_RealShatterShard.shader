Shader "Custom/Longjian_RealShatterShard"
{
    Properties
    {
        _CoreTint        ("Clear Glass Core Tint", Color) = (0.12, 0.42, 0.72, 1.0)
        _EdgeColor       ("Razor Crystal Rim Color", Color) = (0.86, 0.97, 1.0, 1.0)
        _RefractStrength ("Refraction Distortion", Range(0.0, 0.10)) = 0.038
        _RimPower        ("Edge Rim Sharpness", Range(0.5, 4.0)) = 1.25
        _RimBoost        ("Edge Brightness", Range(0.5, 5.0)) = 3.20
        _GlintStrength   ("Tumbling Specular Glint", Range(0.0, 6.0)) = 3.80
    }
    SubShader
    {
        Tags { "Queue"="Transparent+32" "RenderType"="Transparent" "IgnoreProjector"="True" }
        // Reuses the exact shared named GrabPass from RealGlacialIce (0 extra GrabPass cost!)
        GrabPass { "_LongjianIceGrab" }

        Pass
        {
            Name "REAL_SHATTER_SHARD"
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _LongjianIceGrab;
            fixed4 _CoreTint;
            fixed4 _EdgeColor;
            float _RefractStrength;
            float _RimPower;
            float _RimBoost;
            float _GlintStrength;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv     : TEXCOORD0;
                fixed4 color  : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos      : SV_POSITION;
                float4 grabPos  : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float3 wNorm    : TEXCOORD2;
                float2 uv       : TEXCOORD3;
                fixed4 color    : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.grabPos = ComputeGrabScreenPos(o.pos);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wNorm = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 wNorm = normalize(i.wNorm) * ((facing >= 0.0) ? 1.0 : -1.0);
                float3 viewDir = normalize(UnityWorldSpaceViewDir(i.worldPos));

                // Background crystal refraction through wafer-thin broken glass!
                float3 vNorm = mul((float3x3)UNITY_MATRIX_V, wNorm);
                float4 grabUV = i.grabPos;
                grabUV.xy += vNorm.xy * _RefractStrength * grabUV.w;
                float3 bg = tex2Dproj(_LongjianIceGrab, UNITY_PROJ_COORD(grabUV)).rgb;

                // Combine geometric Fresnel + UV perimeter bevel (uv.y = 1 right along jagged shard edges!)
                float ndotv = saturate(abs(dot(wNorm, viewDir)));
                float fres = pow(1.0 - ndotv, _RimPower);
                float edgeLine = smoothstep(0.62, 0.98, i.uv.y);
                float crystalRim = saturate(fres * 0.85 + edgeLine * 0.92);

                // Sharp tumbling diamond glints from 3 studio light angles (twinkles realistically as shards rotate!)
                float3 l1 = normalize(float3( 0.42, 0.78,  0.46));
                float3 l2 = normalize(float3(-0.62, 0.48, -0.62));
                float3 l3 = normalize(float3( 0.15, 0.95, -0.25));
                float g1 = pow(saturate(abs(dot(wNorm, normalize(l1 + viewDir)))), 88.0);
                float g2 = pow(saturate(abs(dot(wNorm, normalize(l2 + viewDir)))), 64.0) * 0.80;
                float g3 = pow(saturate(abs(dot(wNorm, normalize(l3 + viewDir)))), 96.0) * 0.70;
                float glint = (g1 + g2 + g3) * _GlintStrength;

                // Real solid chiseled glacial crystal chunk (refraction + world cubemap mirror facets + sharp Fresnel edges + glints)
                float facet = saturate(dot(wNorm, l1) * 0.55 + 0.45);
                float3 reflDir = reflect(-viewDir, wNorm);
                float3 envRefl = DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflDir, 0.35), unity_SpecCube0_HDR);
                envRefl = max(envRefl, lerp(float3(0.18, 0.30, 0.45), float3(0.75, 0.91, 1.0), saturate(reflDir.y * 0.6 + 0.4)) * 0.70);

                float3 interior = lerp(bg * float3(0.65, 0.84, 1.04), _CoreTint.rgb * (0.50 + 0.75 * facet), 0.42);
                interior = lerp(interior, envRefl * float3(0.86, 0.96, 1.05), saturate(fres * 0.62 + 0.14));
                float3 col = interior + _EdgeColor.rgb * (crystalRim * _RimBoost * 0.48) + float3(0.92, 0.98, 1.0) * glint * 0.68;
                float alpha = saturate((0.46 + crystalRim * 0.52 + glint * 0.35) * i.color.a);
                return fixed4(col * i.color.rgb, alpha);
            }
            ENDCG
        }
    }
    FallBack Off
}
