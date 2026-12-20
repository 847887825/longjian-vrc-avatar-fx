Shader "Custom/Longjian_SoftCryoMist"
{
    Properties
    {
        _MainTex      ("Soft Cryo Vapor Texture (RGBA)", 2D) = "white" {}
        _TintColor    ("Low-Sat Cold Vapor Tint", Color) = (0.90, 0.95, 0.99, 1.0)
        _InvFade      ("Soft Particle Depth Fade", Range(0.05, 4.0)) = 0.85
        _SoftEdge     ("Radial Feather Softness", Range(0.2, 2.5)) = 1.15
        _Brightness   ("Vapor Brightness", Range(0.2, 2.0)) = 1.04
        _FlipbookMode ("Use Fluid Flipbook Alpha (0=Cloud, 1=8x8)", Float) = 0.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+40" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "SOFT_CRYO_MIST"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            fixed4 _TintColor;
            float _InvFade;
            float _SoftEdge;
            float _Brightness;
            float _FlipbookMode;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color  : COLOR;
                float2 uv     : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos      : SV_POSITION;
                fixed4 color    : COLOR;
                float2 uv       : TEXCOORD0;
                float4 projPos  : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.projPos = ComputeScreenPos(o.pos);
                COMPUTE_EYEDEPTH(o.projPos.z);
                o.color = v.color;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                // Depth Soft Particles fade (gracefully falls back to 1.0 when camera has no depth texture!)
                float softFade = 1.0;
                float rawDepth = SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.projPos));
                float sceneZ = LinearEyeDepth(rawDepth);
                float partZ  = i.projPos.z;
                if (sceneZ > 0.01 && sceneZ < (_ProjectionParams.z * 0.995))
                {
                    softFade = saturate(_InvFade * (sceneZ - partZ));
                }

                fixed4 tex = tex2D(_MainTex, i.uv);
                float3 vaporCol;
                float alpha;

                if (_FlipbookMode > 0.5)
                {
                    // True 8x8 fluid-baked RGBA smoke flipbook (Unity Technologies WispySmoke):
                    // Pure tex.a masks each animated puff cleanly; RGB provides subtle volumetric self-shading lifted to frosty white-blue!
                    float volShade = lerp(0.76, 1.08, saturate(tex.r * 1.25));
                    vaporCol = _TintColor.rgb * i.color.rgb * volShade * _Brightness;
                    alpha = saturate(tex.a * _TintColor.a * i.color.a * softFade);
                }
                else
                {
                    // Single cloud / aerodynamic streak texture with smooth radial feather
                    float2 d = (i.uv - 0.5) * 2.0;
                    float radial = pow(saturate(1.0 - dot(d, d)), _SoftEdge);
                    float lumAlpha = max(tex.a, dot(tex.rgb, float3(0.33, 0.34, 0.33)));
                    vaporCol = lerp(float3(0.92, 0.96, 1.0), tex.rgb * _TintColor.rgb * i.color.rgb, 0.72) * _Brightness;
                    alpha = saturate(lumAlpha * radial * _TintColor.a * i.color.a * softFade);
                }

                if (alpha <= 0.002) discard;
                return fixed4(vaporCol, alpha);
            }
            ENDCG
        }
    }
    FallBack Off
}
