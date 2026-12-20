Shader "Custom/Longjian_RealIceBlade"
{
    Properties
    {
        _CoreColor       ("Translucent Glass Core", Color) = (0.16, 0.42, 0.68, 1.0)
        _RimColor        ("Razor Crystal Edge Glow", Color) = (0.85, 0.97, 1.0, 1.0)
        _RefractStrength ("Glass Refraction", Range(0.0, 0.1)) = 0.032
        _RimPower        ("Edge Rim Sharpness", Range(0.6, 5.0)) = 1.65
        _RimBoost        ("Edge Glow Intensity", Range(0.5, 4.0)) = 2.65
    }
    SubShader
    {
        Tags { "Queue"="Transparent+30" "RenderType"="Transparent" "IgnoreProjector"="True" }
        GrabPass { "_LongjianIceGrab" }

        Pass
        {
            Name "REAL_ICE_BLADE"
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _LongjianIceGrab;
            fixed4 _CoreColor;
            fixed4 _RimColor;
            float _RefractStrength;
            float _RimPower;
            float _RimBoost;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color  : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos      : SV_POSITION;
                float4 grabPos  : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float3 wNorm    : TEXCOORD2;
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
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 wNorm = normalize(i.wNorm);
                float3 viewDir = normalize(UnityWorldSpaceViewDir(i.worldPos));
                float ndotv = saturate(abs(dot(wNorm, viewDir)));
                float fres = pow(1.0 - ndotv, _RimPower);

                float3 vNorm = mul((float3x3)UNITY_MATRIX_V, wNorm);
                float4 grabUV = i.grabPos;
                grabUV.xy += vNorm.xy * _RefractStrength * grabUV.w;
                float3 bg = tex2Dproj(_LongjianIceGrab, UNITY_PROJ_COORD(grabUV)).rgb;

                // Solid translucent glacial crystal ice spike: real refraction + world cubemap crystal reflection + crisp Fresnel edges!
                float3 light1 = normalize(float3(-0.42, 0.78, 0.45));
                float facet = saturate(dot(wNorm, light1) * 0.55 + 0.45);
                float3 reflDir = reflect(-viewDir, wNorm);
                float3 envRefl = DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflDir, 0.5), unity_SpecCube0_HDR);
                envRefl = max(envRefl, lerp(float3(0.18, 0.30, 0.44), float3(0.70, 0.88, 1.0), saturate(reflDir.y * 0.6 + 0.4)) * 0.65);

                float3 glassCore = lerp(bg * float3(0.62, 0.82, 1.02), _CoreColor.rgb * (0.55 + 0.70 * facet), 0.48);
                glassCore = lerp(glassCore, envRefl * float3(0.84, 0.95, 1.04), saturate(fres * 0.58 + 0.12));
                float3 h1 = normalize(float3(0.35, 0.80, 0.48) + viewDir);
                float3 h2 = normalize(float3(-0.60, 0.40, -0.68) + viewDir);
                float spec = (pow(saturate(abs(dot(wNorm, h1))), 96.0) * 1.45 + pow(saturate(abs(dot(wNorm, h2))), 58.0) * 0.70);
                float3 col = glassCore + _RimColor.rgb * (fres * _RimBoost * 0.56 + 0.04) + float3(0.88, 0.97, 1.0) * spec;
                float alpha = saturate((0.56 + fres * 0.42 + spec * 0.30) * i.color.a);
                return fixed4(col * i.color.rgb, alpha);
            }
            ENDCG
        }
    }
    FallBack Off
}
