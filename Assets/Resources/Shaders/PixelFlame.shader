Shader "Medieval/PixelFlame"
{
    // 真實火焰：程序化火舌（fbm 噪聲向上捲動）+ 上升火星，圓柱 billboard。
    // 每個火源一個 quad，位置/大小從 _FlameDat 讀（xyz 位置, w 大小）。
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0
            #include "PixelCommon.cginc"
            Texture2D<float4> _FlameDat;
            float _FlameCount;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 sp : TEXCOORD1; float3 seed : TEXCOORD2; float2 z : TEXCOORD3; };

            float Fbm2(float2 p)
            {
                float v = 0, a = 0.55;
                [unroll] for (int i = 0; i < 4; i++) { v += a * VNoise(p); p = p * 2.13 + float2(7.3, 3.1); a *= 0.5; }
                return v;
            }

            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o; o = (v2f)0;
                int id = (int)(v.x + 0.5);
                if (id >= (int)_FlameCount) { o.pos = float4(0, 0, -2, 1); return o; }
                float4 f = _FlameDat.Load(int3(id, 0, 0));
                float size = f.w;
                float t = _PixTime;
                float seed = Hash21(f.xz * 0.37 + f.y) * 40;
                // 跳動：高度與寬度以不同頻率呼吸
                float flick = 0.90 + 0.10 * sin(t * 11 + seed * 7) * sin(t * 5.3 + seed * 3) + 0.06 * sin(t * 23 + seed * 13);
                float h = size * 1.65 * flick;
                float w = size * 0.66 * (2 - flick) * 0.92;
                float3 toCam = _WorldSpaceCameraPos - f.xyz; toCam.y = 0;
                float dist = length(toCam);
                float3 right = dist > 0.01 ? normalize(cross(float3(0, 1, 0), toCam / dist)) : float3(1, 0, 0);
                // quad 高度多留 45% 給火星上升區
                float totalH = h * 1.45;
                float3 wp = f.xyz + right * (uv.x * w) + float3(0, 1, 0) * ((uv.y * 0.5 + 0.5) * totalH - size * 0.06);
                o.pos = UnityWorldToClipPos(wp);
                o.uv = float2(uv.x, uv.y * 0.5 + 0.5);
                o.sp = PixScreenPos(o.pos);
                o.seed = float3(seed, h / totalH, size);
                o.z = float2(-mul(UNITY_MATRIX_V, float4(wp, 1)).z, size);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float seed = i.seed.x;
                float flameTop = i.seed.y;              // 火焰本體佔 quad 高度比例
                float2 p = float2(i.uv.x, i.uv.y / flameTop); // p.y: 0 底部 → 1 火舌尖
                float t = _PixTime;
                float4 col = 0;
                if (p.y < 1.15)
                {
                    // 上升捲動噪聲：越往上扭曲越大，火舌分叉
                    float rise = t * 2.6;
                    float n1 = Fbm2(float2(p.x * 2.4 + seed, p.y * 2.2 - rise));
                    float n2 = Fbm2(float2(p.x * 4.6 - seed * 1.7, p.y * 3.8 - rise * 1.55));
                    float sway = sin(t * 3.1 + seed + p.y * 4.5) * 0.10 * p.y
                               + (n1 - 0.5) * 0.85 * p.y * p.y
                               + (n2 - 0.5) * 0.30 * p.y;
                    float x = p.x + sway;
                    // 火焰寬度輪廓：底部寬、向上收尖
                    float width = 0.46 * pow(saturate(1 - p.y * 0.92), 0.62) + 0.05;
                    float body = 1 - abs(x) / max(width, 0.001);
                    body += (n2 - 0.5) * 0.9 * smoothstep(0.15, 0.95, p.y);
                    body += (n1 - 0.5) * 0.55;
                    float flame = smoothstep(0.0, 0.55, body) * smoothstep(1.12, 0.72, p.y + (n1 - 0.5) * 0.35);
                    flame *= smoothstep(-0.02, 0.10, p.y);
                    // 溫度色階：白黃核心 → 金黃 → 橘 → 深紅邊緣
                    float temp = saturate(body * 1.15 - p.y * 0.55 + (n2 - 0.5) * 0.35);
                    float3 c = lerp(float3(0.55, 0.08, 0.01), float3(1.0, 0.32, 0.03), smoothstep(0.05, 0.42, temp));
                    c = lerp(c, float3(1.0, 0.62, 0.10), smoothstep(0.40, 0.68, temp));
                    c = lerp(c, float3(1.0, 0.88, 0.45), smoothstep(0.66, 0.90, temp));
                    c = lerp(c, float3(1.0, 0.98, 0.88), smoothstep(0.88, 1.05, temp));
                    // 根部一點藍焰
                    float blue = smoothstep(0.16, 0.0, p.y) * smoothstep(0.35, 0.0, abs(x));
                    c = lerp(c, float3(0.25, 0.45, 1.0), blue * 0.55);
                    float bright = 1.6 + 1.5 * temp;
                    col = float4(c * bright, flame);
                }
                // 火星：小亮點螺旋上升，越升越暗
                {
                    float2 sp = float2(i.uv.x * 1.6, i.uv.y * 2.2);
                    float2 cell = float2(floor(sp.x * 3 + seed), 0);
                    [unroll] for (int k = 0; k < 3; k++)
                    {
                        float h1 = Hash21(float2(seed + k * 17.3, k * 3.7));
                        float life = frac(t * (0.35 + h1 * 0.4) + h1 * 7);
                        float ex = (h1 - 0.5) * 0.55 + sin(life * 9 + seed + k * 2.4) * 0.16 * life;
                        float ey = life * 1.38;
                        float2 d = float2(i.uv.x - ex, i.uv.y - ey);
                        d.x *= 1.7;
                        float spark = smoothstep(0.016, 0.004, length(d)) * (1 - life) * step(0.25, h1);
                        col.rgb += float3(1.0, 0.55, 0.15) * spark * 2.4;
                        col.a = max(col.a, spark);
                    }
                }
                // 軟粒子：貼近地面/牆面淡出
                float zb = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.sp.xy / i.sp.w));
                float soft = saturate((zb - i.z.x) / max(i.z.y, 0.05) + 0.6);
                col.a *= soft;
                if (col.a < 0.004) discard;
                return col;
            }
            ENDHLSL
        }
    }
}
