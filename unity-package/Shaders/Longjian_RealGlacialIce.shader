Shader "Custom/Longjian_RealGlacialIce"
{
    Properties
    {
        _DeepColor       ("Deep Glacier Core Color", Color) = (0.14, 0.34, 0.56, 1.0)
        _EdgeColor       ("Frosted Crystal Edge Color", Color) = (0.88, 0.96, 1.0, 1.0)
        _BaseGlowColor   ("Cryo Ground Glow Color", Color) = (0.72, 0.95, 1.0, 1.0)
        _BumpMap         ("Ice Surface Normal", 2D) = "bump" {}
        _CrackTex        ("Interior Fracture Cracks", 2D) = "black" {}
        _FrostMask       ("Frost Grain Mask", 2D) = "gray" {}
        _BumpScale       ("Normal Strength", Range(0.0, 2.0)) = 0.85
        _RefractStrength ("Refraction Distortion", Range(0.0, 0.12)) = 0.042
        _ParallaxDepth   ("3D Interior Crack Depth", Range(0.0, 0.25)) = 0.095
        _FresnelPower    ("Crystal Edge Fresnel Power", Range(0.8, 6.0)) = 2.35
        _FresnelBoost    ("Crystal Edge Brightness", Range(0.0, 3.0)) = 1.45
        _BaseGlowHeight  ("Base Cryo Glow Height", Range(0.05, 0.8)) = 0.34
        _BaseGlowStr     ("Base Cryo Glow Strength", Range(0.0, 3.5)) = 1.65
        _SpecPower       ("Specular Tightness", Range(8.0, 256.0)) = 96.0
        _SpecStrength    ("Specular Strength", Range(0.0, 4.0)) = 1.85
        _Opacity         ("Ice Density", Range(0.1, 1.0)) = 0.72
        _CrackFlash      ("Pre-Shatter Fracture Flash", Range(0.0, 5.0)) = 0.0
        _ShatterProgress ("Shatter Fracture Split", Range(0.0, 1.0)) = 0.0
        _IceAlpha        ("Master Fade", Range(0.0, 1.0)) = 1.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 200

        // Shared named GrabPass executes ONCE per frame for ALL realistic ice crystals & blades!
        GrabPass { "_LongjianIceGrab" }

        Pass
        {
            Name "REAL_GLACIAL_ICE"
            Cull Off
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _LongjianIceGrab;
            float4 _LongjianIceGrab_TexelSize;

            sampler2D _BumpMap;   float4 _BumpMap_ST;
            sampler2D _CrackTex;  float4 _CrackTex_ST;
            sampler2D _FrostMask;

            fixed4 _DeepColor;
            fixed4 _EdgeColor;
            fixed4 _BaseGlowColor;
            float _BumpScale;
            float _RefractStrength;
            float _ParallaxDepth;
            float _FresnelPower;
            float _FresnelBoost;
            float _BaseGlowHeight;
            float _BaseGlowStr;
            float _SpecPower;
            float _SpecStrength;
            float _Opacity;
            float _CrackFlash;
            float _ShatterProgress;
            float _IceAlpha;

            struct appdata
            {
                float4 vertex  : POSITION;
                float3 normal  : NORMAL;
                float4 tangent : TANGENT;
                float2 uv      : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos      : SV_POSITION;
                float2 uv       : TEXCOORD0;
                float4 grabPos  : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                float3 tSpace0  : TEXCOORD3;
                float3 tSpace1  : TEXCOORD4;
                float3 tSpace2  : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.grabPos = ComputeGrabScreenPos(o.pos);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;

                float3 wNorm = UnityObjectToWorldNormal(v.normal);
                float3 wTang = UnityObjectToWorldDir(v.tangent.xyz);
                float tangentSign = v.tangent.w * unity_WorldTransformParams.w;
                float3 wBitan = cross(wNorm, wTang) * tangentSign;

                o.tSpace0 = float3(wTang.x, wBitan.x, wNorm.x);
                o.tSpace1 = float3(wTang.y, wBitan.y, wNorm.y);
                o.tSpace2 = float3(wTang.z, wBitan.z, wNorm.z);
                return o;
            }

            fixed4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (_IceAlpha <= 0.005) discard;

                float3 viewDir = normalize(UnityWorldSpaceViewDir(i.worldPos));
                float2 tileUV = i.uv * _BumpMap_ST.xy + _BumpMap_ST.zw;

                // Crisp tangent-space crystal fracture normal (no UnityStandardUtils dependency)
                float3 tNorm = UnpackNormal(tex2D(_BumpMap, tileUV));
                tNorm.xy *= _BumpScale;
                tNorm = normalize(tNorm);
                float3 wGeoNorm = normalize(float3(i.tSpace0.z, i.tSpace1.z, i.tSpace2.z));
                float3 wNorm = normalize(float3(
                    dot(i.tSpace0, tNorm),
                    dot(i.tSpace1, tNorm),
                    dot(i.tSpace2, tNorm)
                ));
                float faceSign = (facing >= 0.0) ? 1.0 : -1.0;
                wNorm *= faceSign;
                wGeoNorm *= faceSign;

                // View vector in tangent space for 2-layer 3D parallax interior ice cracks!
                float3 tView = normalize(float3(
                    dot(float3(i.tSpace0.x, i.tSpace1.x, i.tSpace2.x), viewDir),
                    dot(float3(i.tSpace0.y, i.tSpace1.y, i.tSpace2.y), viewDir),
                    max(0.15, abs(dot(float3(i.tSpace0.z, i.tSpace1.z, i.tSpace2.z), viewDir)))
                ));
                float2 crackUV1 = tileUV * 1.15 - (tView.xy / tView.z) * (_ParallaxDepth * 0.45);
                float2 crackUV2 = tileUV * 1.85 - (tView.xy / tView.z) * (_ParallaxDepth * 1.15) + float2(0.31, 0.17);
                float crack1 = tex2D(_CrackTex, crackUV1).r;
                float crack2 = tex2D(_CrackTex, crackUV2).r;
                float internalCracks = saturate(crack1 * 0.80 + crack2 * 0.55);

                float frostGrain = tex2D(_FrostMask, tileUV * 1.6).r;

                // Realistic fracture-cell shatter breakup (top breaks into jagged chunks first, racing down along cracks!)
                float shatterEdgeGlow = 0.0;
                if (_ShatterProgress > 0.001)
                {
                    // Coarse jagged crystal fracture pattern combined with height (i.uv.y: 1=tip breaks slightly earlier than 0=base)
                    float cellNoise = saturate(frostGrain * 0.62 + (1.0 - crack1) * 0.38);
                    float breakMetric = cellNoise * 0.68 + (1.0 - i.uv.y) * 0.32;
                    float thresh = _ShatterProgress * 1.08;
                    if (breakMetric < thresh) discard;
                    // Razor bright frosted fracture rim right along the breaking crystal edge!
                    shatterEdgeGlow = smoothstep(0.14, 0.0, breakMetric - thresh) * 1.65;
                }

                // Subtle upward frost-fiber streaks rising from the erupting base
                float baseStreaks = tex2D(_CrackTex, float2(tileUV.x * 2.4, tileUV.y * 0.55)).r;

                // Real-time background refraction through the translucent glacier crystal!
                float3 vNorm = mul((float3x3)UNITY_MATRIX_V, wNorm);
                float4 grabUV = i.grabPos;
                grabUV.xy += vNorm.xy * _RefractStrength * grabUV.w;
                float3 bgRefract = tex2Dproj(_LongjianIceGrab, UNITY_PROJ_COORD(grabUV)).rgb;

                // Fresnel edge factor combining geometric hard crystal facets + fine micro-normal!
                float ndotvGeo = saturate(abs(dot(wGeoNorm, viewDir)));
                float ndotv = saturate(abs(dot(wNorm, viewDir)));
                float fresnel = saturate(pow(1.0 - ndotvGeo, _FresnelPower) * 0.72 + pow(1.0 - ndotv, _FresnelPower) * 0.45);

                // Dual studio/sun specular crystal flashes + REAL PBR Roughness-driven environment cubemap reflection!
                float3 light1 = normalize(float3(-0.45, 0.78, 0.45));
                float3 light2 = normalize(float3( 0.65, 0.35, -0.65));
                float facetCatch = saturate(dot(wGeoNorm, light1) * 0.55 + 0.45);
                float specTight = lerp(_SpecPower * 1.25, _SpecPower * 0.32, saturate(frostGrain * 1.35));
                float spec1 = pow(saturate(dot(wNorm, normalize(light1 + viewDir))), specTight);
                float spec2 = pow(saturate(dot(wNorm, normalize(light2 + viewDir))), specTight * 0.55) * 0.55;
                float3 specCol = (spec1 + spec2) * _SpecStrength * float3(0.88, 0.97, 1.0) * (1.15 - frostGrain * 0.45);

                float3 reflDir = reflect(-viewDir, wNorm);
                float3 envRefl = DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflDir, saturate(frostGrain * 1.25) * 4.5), unity_SpecCube0_HDR);
                envRefl = max(envRefl, lerp(float3(0.16, 0.28, 0.42), float3(0.72, 0.90, 1.0), saturate(reflDir.y * 0.6 + 0.4)) * 0.62);

                // Combine refracted world + deep glacier steel-blue absorption + glossy cubemap facet reflection!
                float absorb = saturate(_Opacity * (0.34 + 0.48 * (1.0 - ndotvGeo) + frostGrain * 0.24));
                float3 deepFacetCol = _DeepColor.rgb * (0.48 + 0.72 * facetCatch + 0.34 * frostGrain);
                float3 iceBody = lerp(bgRefract * float3(0.66, 0.84, 1.04), deepFacetCol, absorb);
                iceBody = lerp(iceBody, envRefl * float3(0.82, 0.94, 1.04), saturate(fresnel * 0.48 + (1.0 - frostGrain) * 0.16));

                // Internal 3D parallax cracks catch bright cyan-white light inside the ice block!
                // When _CrackFlash surges right before shattering (shatter_seq Frame 3), fracture veins blaze electric cyan-white!
                float fractureVeins = pow(saturate(internalCracks * 1.15), 1.45);
                iceBody += internalCracks * float3(0.42, 0.76, 0.98) * (0.40 + 0.70 * (1.0 - ndotv));
                iceBody += float3(0.68, 0.95, 1.0) * (fractureVeins * 2.5 + 0.05) * _CrackFlash;

                // Razor-bright frosted crystal edges & facet ridges!
                float3 edgeFrosted = _EdgeColor.rgb * fresnel * _FresnelBoost * (0.78 + 0.40 * frostGrain) * (1.0 + _CrackFlash * 0.35);

                // Luminous cryo freeze glow rising from ground base (uv.y = 0 at base -> 1 at razor tip!)
                float baseMask = pow(saturate(1.0 - i.uv.y / max(0.05, _BaseGlowHeight)), 1.65);
                float3 baseGlow = _BaseGlowColor.rgb * baseMask * _BaseGlowStr * (0.65 + 0.55 * frostGrain + 0.45 * baseStreaks) * (1.0 + _CrackFlash * 0.25);

                float3 finalCol = iceBody + edgeFrosted + specCol + baseGlow + float3(0.75, 0.96, 1.0) * shatterEdgeGlow;
                return fixed4(finalCol, _IceAlpha);
            }
            ENDCG
        }
    }
    FallBack Off
}
