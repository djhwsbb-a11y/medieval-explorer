Shader "Medieval/PixelGlow"
{
    // 燈火在空氣中的光暈
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" }
        Blend One One ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0
            #include "PixelCommon.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float _Count, _Power;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 sp : TEXCOORD1; float3 col : TEXCOORD2; float2 z : TEXCOORD3; };
            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o; UNITY_INITIALIZE_OUTPUT(v2f, o); int id = (int)(v.x + 1.5); if (id > (int)_Count) { o.pos = float4(0, 0, -2, 1); return o; }
                float4 p = _LampDat.Load(int3(id, 0, 0)); float dist = distance(p.xyz, _WorldSpaceCameraPos); float r = 0.9 + p.w * 0.17 + dist * 0.006;
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz; float3 wp = p.xyz + (right * uv.x + up * uv.y) * r;
                o.pos = UnityWorldToClipPos(wp); o.uv = uv; o.sp = PixScreenPos(o.pos); o.z = float2(-mul(UNITY_MATRIX_V, float4(wp, 1)).z, r);
                o.col = _LampDat.Load(int3(id, 1, 0)).rgb * _Power * saturate(dist * 0.35 - 0.3) * saturate(1.15 - dist / 900); return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float d = saturate(1 - length(i.uv)); float zb = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.sp.xy / i.sp.w));
                float soft = saturate((zb - i.z.x) / i.z.y + 0.75); float g = d * d * (0.35 + 0.65 * d); float b = (Bayer(i.pos.xy) - 0.5) * 0.02;
                return float4(max(0, i.col * soft * (g * 0.34 + (g > 0.01 ? b : 0) * 0.5)), 0);
            }
            ENDHLSL
        }
    }
}
