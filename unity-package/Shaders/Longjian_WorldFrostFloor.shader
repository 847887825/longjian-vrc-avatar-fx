Shader "Custom/Longjian_WorldFrostFloor"
{
    Properties
    {
        _MainTex         ("Radial Frost Mask (RGBA)", 2D) = "white" {}
        _BumpMap         ("Ice Crack Normal Map", 2D) = "bump" {}
        _DetailCrackTex  ("Tiled Micro Ice Cracks", 2D) = "black" {}
        _FrostMask       ("Frost Grain / Roughness Mask", 2D) = "gray" {}
        _DetailScale     ("Ice Tile Scale (World)", Float) = 18.0
        _BumpScale       ("Surface Normal Strength", Range(0.0, 2.0)) = 0.85
        _RefractStrength ("Ground Ice Refraction", Range(0.0, 0.05)) = 0.012
        _Color           ("Glacial Ice Tint", Color) = (0.78, 0.90, 0.98, 1.0)
        _ReflectStrength ("Mirror Reflection Strength", Range(0.0, 2.5)) = 1.15
        _Smoothness      ("Ice Mirror Smoothness", Range(0.5, 0.99)) = 0.94
        _CrackDepth      ("Voronoi Crack Strength", Range(0.0, 2.5)) = 1.35
        _ExpandRadius    ("Expand Progress (0..1)", Range(0.0, 1.15)) = 1.0
        _EdgeGlowColor   ("Freezing Front Hoarfrost Color", Color) = (0.82, 0.95, 1.0, 1.0)
        _Intensity       ("Overall Brightness", Range(0.0, 2.0)) = 1.05
        _Alpha           ("Master Alpha", Range(0.0, 1.0)) = 0.92
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }

        // Capture real world ground underneath so ice glazes & refracts the actual surface instead of looking like a flat sticker!
        GrabPass { "_LongjianFloorGrab" }

        Pass
        {
            Name "GLACIAL_MIRROR_FROST_FLOOR"
            Cull Off
            ZWrite Off
            Offset -1, -1
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _LongjianFloorGrab;
            sampler2D _MainTex;
            sampler2D _BumpMap;
            sampler2D _DetailCrackTex;
            sampler2D _FrostMask;

            float _DetailScale;
            float _BumpScale;
            float _RefractStrength;
            fixed4 _Color;
            float _ReflectStrength;
            float _Smoothness;
            float _CrackDepth;
            float _ExpandRadius;
            fixed4 _EdgeGlowColor;
            float _Intensity;
            float _Alpha;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos      : SV_POSITION;
                float2 uv       : TEXCOORD0;
                float4 grabPos  : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Fast deterministic 2D hash for procedural Voronoi ice fractures
            float2 hash22(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            // Procedural Voronoi distance-to-edge (x = ridge proximity 0..1, y = cell height)
            float2 voronoiCracks(float2 x)
            {
                float2 n = floor(x);
                float2 f = frac(x);

                float2 mg, mr;
                float md = 8.0;
                for (int j = -1; j <= 1; j++)
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        float2 g = float2((float)i, (float)j);
                        float2 o = hash22(n + g);
                        float2 r = g + o - f;
                        float d = dot(r, r);
                        if (d < md)
                        {
                            md = d;
                            mr = r;
                            mg = g;
                        }
                    }
                }

                // True distance to closest Voronoi cell border -> razor-sharp ice fracture lines!
                float edgeDist = 8.0;
                for (int j2 = -1; j2 <= 1; j2++)
                {
                    for (int i2 = -1; i2 <= 1; i2++)
                    {
                        float2 g = mg + float2((float)i2, (float)j2);
                        float2 o = hash22(n + g);
                        float2 r = g + o - f;
                        if (dot(mr - r, mr - r) > 0.0001)
                        {
                            edgeDist = min(edgeDist, dot(0.5 * (mr + r), normalize(r - mr)));
                        }
                    }
                }
                return float2(edgeDist, sqrt(md));
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.grabPos = ComputeGrabScreenPos(o.pos);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (_Alpha <= 0.005 || _ExpandRadius <= 0.005) discard;

                float2 centered = (i.uv - 0.5) * 2.0;
                float r = length(centered);
                // Soft outer world boundary fade so the 60m mesh never shows a square cut
                float outerBounds = 1.0 - smoothstep(0.84, 0.99, r);
                if (outerBounds <= 0.001) discard;

                float3 viewDir = normalize(UnityWorldSpaceViewDir(i.worldPos));
                // Smooth horizon anti-aliasing factor (eliminates sub-pixel Voronoi & normal sparkle near the distant horizon!)
                float flatNdotV = saturate(viewDir.y);
                float horizonAA = saturate(flatNdotV * 4.5) * (1.0 - smoothstep(0.45, 0.92, r));

                // Dual-scale procedural Voronoi fracture network with fwidth anti-aliasing!
                float2 pMacro = centered * 9.5;
                float2 vMacro = voronoiCracks(pMacro);
                float2 pFine  = centered * 24.0 + float2(3.1, -1.7);
                float2 vFine  = voronoiCracks(pFine);

                float fwMacro = max(0.085, fwidth(vMacro.x) * 1.6);
                float fwFine  = max(0.11,  fwidth(vFine.x) * 1.8);
                float macroRidge = 1.0 - smoothstep(0.0, fwMacro, vMacro.x);
                float fineRidge  = (1.0 - smoothstep(0.0, fwFine,  vFine.x)) * horizonAA;
                float crackWeb   = saturate(macroRidge * (0.45 + 0.45 * horizonAA) + fineRidge * 0.55);

                // Real ambientCG Ice003 PBR Displacement (dark seams = deep fracture cracks) & Roughness (dark = mirror, bright = frost scratches)!
                float2 tileUV = i.uv * _DetailScale;
                float disp1 = tex2D(_DetailCrackTex, tileUV).r;
                float disp2 = tex2D(_DetailCrackTex, tileUV * 0.42 + float2(0.37, 0.61)).r;
                // Invert displacement valleys into sharp internal glacial stress fractures & hairlines
                float pbrCracks = saturate((1.0 - disp1) * 1.85 + (1.0 - disp2) * 1.15);
                float texCracks = saturate(pbrCracks) * (0.35 + 0.65 * horizonAA);

                float pbrRough1 = tex2D(_FrostMask, tileUV * 0.95).r;
                float pbrRough2 = tex2D(_FrostMask, tileUV * 0.38 - float2(0.19, 0.43)).r;
                float pbrRoughness = saturate(pbrRough1 * 0.68 + pbrRough2 * 0.32);
                float organicNoise = saturate(pbrRoughness * 1.45);

                // Inch-by-inch procedural crack-creeping freeze front!
                // Leading Voronoi veins + real PBR ice fissures race ahead along ground cracks, then solidify behind!
                float leadOffset = crackWeb * 0.095 + texCracks * 0.065 + organicNoise * 0.055;
                float freezeProgress = (_ExpandRadius * 1.04) - (r - leadOffset);

                // Alpha-clipped crisp crystallization front (NOT a soft blurry circle!)
                clip(freezeProgress);

                // Crisp hoarfrost crystallization wave right along the advancing jagged ice edge
                float advanceFront = smoothstep(0.075, 0.0, freezeProgress) * (1.0 - smoothstep(0.96, 1.12, _ExpandRadius));
                float veinFront    = smoothstep(0.14, 0.0, freezeProgress) * saturate(crackWeb * 1.2 + texCracks * 0.85);
                float bodySolid    = smoothstep(0.0, 0.045, freezeProgress);

                // Multi-layer PBR Ice003 NormalGL + Voronoi bevel normal (attenuated cleanly at horizon!)
                float3 nTex1 = UnpackNormal(tex2D(_BumpMap, tileUV * 0.95));
                float3 nTex2 = UnpackNormal(tex2D(_BumpMap, tileUV * 0.38 + float2(0.41, 0.23)));
                float2 voroGrad = (float2(ddx(vMacro.x), ddy(vMacro.x)) * 10.0 + float2(ddx(vFine.x), ddy(vFine.x)) * 5.0) * horizonAA;
                float bumpAtten = _BumpScale * (0.22 + 0.78 * horizonAA);
                float3 localN = normalize(float3(
                    (nTex1.x * 0.72 + nTex2.x * 0.42) * bumpAtten + clamp(voroGrad.x, -0.45, 0.45) * 0.35,
                    (nTex1.y * 0.72 + nTex2.y * 0.42) * bumpAtten + clamp(voroGrad.y, -0.45, 0.45) * 0.35,
                    1.0
                ));
                // Horizontal floor plane: Tangent=+X, Bitangent=+Z, Normal=+Y
                float3 worldNorm = normalize(float3(localN.x, localN.z, localN.y));

                // Subtle parallax subsurface refraction of the REAL ground underneath through glossy ice
                float3 vNorm = mul((float3x3)UNITY_MATRIX_V, worldNorm);
                float4 grabUV = i.grabPos;
                grabUV.xy += vNorm.xy * _RefractStrength * grabUV.w * (0.45 + 0.55 * bodySolid);
                float3 groundBehind = tex2Dproj(_LongjianFloorGrab, UNITY_PROJ_COORD(grabUV)).rgb;

                // Mirror-smooth environment cubemap reflection driven by REAL PBR Ice003 Roughness!
                // Glossy dark roughness areas = mirror-clear black ice; bright roughness scratches = frosted crystal!
                float3 reflDir = reflect(-viewDir, worldNorm);
                float frostRough = saturate((1.0 - _Smoothness) + pbrRoughness * 0.48 + crackWeb * 0.20);
                half4 envSample = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflDir, frostRough * 5.5);
                float3 envRefl = DecodeHDR(envSample, unity_SpecCube0_HDR);
                float3 coldFallbackSky = lerp(float3(0.14, 0.24, 0.36), float3(0.62, 0.80, 0.96), saturate(reflDir.y * 0.65 + 0.35));
                envRefl = max(envRefl, coldFallbackSky * 0.55);

                // Schlick Fresnel (grazing angles look like mirror-slick ice!)
                float ndotv = saturate(dot(worldNorm, viewDir));
                float fresnel = 0.08 + 0.92 * pow(1.0 - ndotv, 3.6);

                // Crisp cold directional mirror specular glints across glossy ice plates (muted in frosted scratches!)
                float3 l1 = normalize(float3(-0.42, 0.78,  0.46));
                float3 l2 = normalize(float3( 0.60, 0.55, -0.58));
                float specExp = lerp(24.0, 200.0, saturate(1.0 - frostRough));
                float spec1 = pow(saturate(dot(worldNorm, normalize(l1 + viewDir))), specExp);
                float spec2 = pow(saturate(dot(worldNorm, normalize(l2 + viewDir))), specExp * 0.65) * 0.55;
                float3 specCol = (spec1 + spec2) * float3(0.86, 0.95, 1.0) * (1.55 - pbrRoughness * 0.75);

                // Physical glaze composition:
                fixed4 radialMask = tex2D(_MainTex, i.uv);
                float frostCoverage = saturate(radialMask.a * 0.45 + pbrRoughness * 0.55 + texCracks * 0.40);
                float3 chilledGround = groundBehind * lerp(float3(0.76, 0.89, 1.02), float3(0.56, 0.78, 0.98), 0.58);
                float3 frostyLayer   = _Color.rgb * (0.65 + 0.35 * pbrRoughness);
                float3 surfaceBase   = lerp(chilledGround, frostyLayer, saturate(frostCoverage * 0.40));

                // Sharp real PBR ice scratches & fractures + macro Voronoi tectonic cracks
                float allCracks = saturate(crackWeb * _CrackDepth * 0.52 + texCracks * 0.62 + smoothstep(0.28, 0.68, pbrRoughness) * 0.45);
                surfaceBase = lerp(surfaceBase, float3(0.86, 0.95, 1.0), saturate(allCracks * 0.68));

                // Blend mirror reflection cleanly via Fresnel + add tight specular & crisp freezing front hoarfrost
                float3 finalCol = lerp(surfaceBase, envRefl * float3(0.80, 0.93, 1.05), saturate(fresnel * _ReflectStrength * 0.68));
                finalCol += specCol * (1.0 - allCracks * 0.45);
                finalCol += _EdgeGlowColor.rgb * (advanceFront * 0.95 + veinFront * 0.55);
                finalCol *= _Intensity;

                // Ground-hugging natural glaze opacity (solid where frozen, crystal-clear alpha-clipped edge, never a muddy sticker)
                float glazeAlpha = saturate((0.46 + fresnel * 0.38 + allCracks * 0.34 + advanceFront * 0.45) * bodySolid * outerBounds * _Alpha);
                return fixed4(finalCol, glazeAlpha);
            }
            ENDCG
        }
    }
    FallBack Off
}
