Shader "Custom/Longjian_OrbitCamOverlay"
{
    Properties
    {
        _MainTex       ("Orbit Camera RenderTexture", 2D) = "black" {}
        _OverlayAlpha  ("Cutscene Fade (0..1)", Range(0.0, 1.0)) = 0.0
        _Letterbox     ("Cinematic Letterbox Height", Range(0.0, 0.15)) = 0.065
        _VignetteCol   ("Icy Edge Vignette", Color) = (0.12, 0.45, 0.85, 0.40)
        _MaxDistance   ("Max Viewer Distance (m)", Range(1.0, 50.0)) = 12.0
        _FadeRange     ("Edge Distance Fade (m)", Range(0.2, 8.0)) = 2.0
        _VideoAspect   ("RenderTexture Aspect Ratio", Float) = 1.7778
        _WindowScale   ("Desktop Screen Fill Scale", Range(0.50, 1.15)) = 1.01
        _VRWindowScale ("VR Cinema Angular Scale", Range(0.35, 1.50)) = 0.90
        _VRDepth       ("VR Convergence Depth (m)", Range(1.2, 8.0)) = 3.0
    }
    SubShader
    {
        Tags { "Queue"="Overlay+400" "RenderType"="Transparent" "IgnoreProjector"="True" "ForceNoShadowCasting"="True" "DisableBatching"="True" }
        Cull Off
        ZTest Always
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _OverlayAlpha;
            float _Letterbox;
            fixed4 _VignetteCol;
            float _MaxDistance;
            float _FadeRange;
            float _VideoAspect;
            float _WindowScale;
            float _VRWindowScale;
            float _VRDepth;
            float _VRChatMirrorMode;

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
                float  distFade : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                // 100% layer-independent self-camera recursion guard!
                bool isSelfOrbitCam = (abs(_ProjectionParams.z - 137.42) < 0.05 && abs(_ProjectionParams.y - 0.083) < 0.005);

                // Shared Cyclopean head pose in VR so Left & Right eyes project the EXACT SAME 3D cinema plane!
                // Eliminates asymmetric-frustum / canted-HMD double-vision (VR重影) completely with zero eye strain!
                #if defined(USING_STEREO_MATRICES)
                    float3 camPos = 0.5 * (unity_StereoWorldSpaceCameraPos[0] + unity_StereoWorldSpaceCameraPos[1]);
                    float3 fwdL = -unity_StereoMatrixV[0][2].xyz;
                    float3 fwdR = -unity_StereoMatrixV[1][2].xyz;
                    float3 upL  =  unity_StereoMatrixV[0][1].xyz;
                    float3 upR  =  unity_StereoMatrixV[1][1].xyz;
                    float3 camForward = normalize(fwdL + fwdR);
                    float3 camUpRaw   = normalize(upL + upR);
                    float3 camRight   = normalize(cross(camUpRaw, camForward));
                    float3 camUp      = normalize(cross(camForward, camRight));
                #else
                    float3 camPos     = _WorldSpaceCameraPos;
                    float3 camRight   = normalize(UNITY_MATRIX_V[0].xyz);
                    float3 camUp      = normalize(UNITY_MATRIX_V[1].xyz);
                    float3 camForward = normalize(-UNITY_MATRIX_V[2].xyz);
                #endif

                // Viewer-to-clone distance check (strictly activates within _MaxDistance = 12m, smooth fade over last 2m!)
                float3 rigCenter = mul(unity_ObjectToWorld, float4(0.0, 0.0, 0.0, 1.0)).xyz;
                float viewerDist = distance(camPos, rigCenter);
                float distFade = 1.0 - smoothstep(max(0.1, _MaxDistance - _FadeRange), max(0.2, _MaxDistance), viewerDist);

                if (isSelfOrbitCam || _OverlayAlpha <= 0.005 || _VRChatMirrorMode > 0.5 || unity_OrthoParams.w > 0.5 || distFade <= 0.001)
                {
                    o.pos = float4(0, 0, 0, 0);
                    o.uv = float2(0, 0);
                    o.distFade = 0.0;
                    return o;
                }

                float videoAspect = max(0.5, _VideoAspect);
                float nearSafe = max(0.25, _ProjectionParams.y * 4.0);
                float farSafe  = max(nearSafe + 1.0, _ProjectionParams.z * 0.45);
                float dist     = clamp(_VRDepth, nearSafe, farSafe);

                float halfW, halfH;
                #if defined(USING_STEREO_MATRICES)
                    // VR: Comfortable stereo-converged 3D IMAX screen at 3.0m depth -> 0 double-vision!
                    halfH = dist * _VRWindowScale;
                    halfW = halfH * videoAspect;
                #else
                    // Desktop / Photo Camera: True Aspect-Fill ("Cover") 100% edge-to-edge fullscreen!
                    float tanHalfFovY = 1.0 / max(0.001, abs(UNITY_MATRIX_P[1][1]));
                    float tanHalfFovX = 1.0 / max(0.001, abs(UNITY_MATRIX_P[0][0]));
                    float screenAspect = tanHalfFovX / tanHalfFovY;
                    if (screenAspect >= videoAspect)
                    {
                        halfW = dist * tanHalfFovX * _WindowScale;
                        halfH = halfW / videoAspect;
                    }
                    else
                    {
                        halfH = dist * tanHalfFovY * _WindowScale;
                        halfW = halfH * videoAspect;
                    }
                #endif

                float2 quadOffset = (v.uv * 2.0 - 1.0) * float2(halfW, halfH);
                float3 worldPos = camPos + camForward * dist + camRight * quadOffset.x + camUp * quadOffset.y;
                o.pos = UnityWorldToClipPos(worldPos);
                o.uv = v.uv;
                o.distFade = distFade;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                bool isSelfOrbitCam = (abs(_ProjectionParams.z - 137.42) < 0.05 && abs(_ProjectionParams.y - 0.083) < 0.005);
                float finalAlpha = _OverlayAlpha * i.distFade;
                if (isSelfOrbitCam || finalAlpha <= 0.005 || _VRChatMirrorMode > 0.5) discard;

                fixed4 p0 = tex2D(_MainTex, float2(0.50, 0.50));
                fixed4 p1 = tex2D(_MainTex, float2(0.25, 0.25));
                fixed4 p2 = tex2D(_MainTex, float2(0.75, 0.25));
                fixed4 p3 = tex2D(_MainTex, float2(0.25, 0.75));
                fixed4 p4 = tex2D(_MainTex, float2(0.75, 0.75));
                float maxAlpha = max(max(p0.a, p1.a), max(p2.a, max(p3.a, p4.a)));
                float sumRgb = dot(p0.rgb + p1.rgb + p2.rgb + p3.rgb + p4.rgb, float3(1.0, 1.0, 1.0));
                // Auto-discard if remote client stripped/disabled Camera_HYJ_Orbit (unrendered RT stays pure 0,0,0,0)
                if (max(maxAlpha, sumRgb) < 0.002) discard;

                fixed3 camCol = tex2D(_MainTex, i.uv).rgb;

                // Subtle icy frost vignette around frame border
                float2 d = abs(i.uv - 0.5) * 2.0;
                float vig = smoothstep(0.78, 1.42, length(d));
                camCol = lerp(camCol, _VignetteCol.rgb, vig * (_VignetteCol.a * 0.55));

                // Sleek anime widescreen letterbox bars (top & bottom)
                float inBar = step(i.uv.y, _Letterbox) + step(1.0 - _Letterbox, i.uv.y);
                camCol = lerp(camCol, float3(0.01, 0.02, 0.04), saturate(inBar));

                return fixed4(camCol, finalAlpha);
            }
            ENDCG
        }
    }
    FallBack Off
}
