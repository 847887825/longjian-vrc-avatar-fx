Shader "Custom/Longjian_HologramVisor"
{
    Properties
    {
        _MainColor   ("Hologram Cyan Color", Color) = (0.18, 0.82, 1.00, 0.78)
        _RimColor    ("Bright Rim Color", Color) = (0.72, 0.96, 1.00, 1.00)
        _VisorAlpha  ("Visor Visibility", Range(0.0, 1.0)) = 1.0
        _ScanDensity ("Scanline Density", Range(5.0, 80.0)) = 36.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+120" "RenderType"="Transparent" "IgnoreProjector"="True" "ForceNoShadowCasting"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            fixed4 _MainColor;
            fixed4 _RimColor;
            float _VisorAlpha;
            float _ScanDensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv     : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos      : SV_POSITION;
                float2 uv       : TEXCOORD0;
                float3 worldN   : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldN = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (_VisorAlpha <= 0.005) discard;

                float3 N = normalize(i.worldN);
                float3 V = normalize(_WorldSpaceCameraPos - i.worldPos);
                float fresnel = pow(1.0 - saturate(abs(dot(N, V))), 2.1);

                // Animated downward holographic scan wave + fine crisp tech scanlines
                float scanLine = 0.82 + 0.18 * sin(i.uv.y * _ScanDensity * 3.14159 - _Time.y * 14.0);
                float sweep = exp(-pow(frac(i.uv.y + _Time.y * 1.4) - 0.5, 2.0) * 32.0);
                float border = smoothstep(0.40, 0.50, abs(i.uv.x - 0.5)) + smoothstep(0.38, 0.50, abs(i.uv.y - 0.5));

                fixed3 col = lerp(_MainColor.rgb, _RimColor.rgb, saturate(fresnel * 0.85 + sweep * 0.7 + border * 0.8));
                col *= (1.15 * scanLine + sweep * 0.55);
                float alpha = saturate((_MainColor.a * 0.68 + fresnel * 0.35 + border * 0.30) * _VisorAlpha);
                return fixed4(col, alpha);
            }
            ENDCG
        }
    }
    FallBack Off
}
