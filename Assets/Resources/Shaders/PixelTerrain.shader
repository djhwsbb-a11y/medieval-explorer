Shader "Medieval/PixelTerrain"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma target 4.0
            #include "PixelCommon.cginc"
                        struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 w0 : COLOR; float4 w1 : TEXCOORD0; float2 ex : TEXCOORD1; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wp : TEXCOORD0;
                float3 n : TEXCOORD1;
                float4 w0 : TEXCOORD2;
                float4 w1 : TEXCOORD3;
                float2 ex : TEXCOORD4;
                            };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.wp = mul(GetObjectToWorldMatrix(), v.vertex).xyz;
                o.pos = UnityWorldToClipPos(o.wp);
                o.n = v.normal; o.w0 = v.w0; o.w1 = v.w1; o.ex = v.ex;
                return o;
            }
            /// 單一地表材質：近處細節、遠處放大旋轉取樣、各材質的色調變化
            float3 LayerAlb(float layer, float2 uv, float2 gx, float2 gy, float3 wp, float3 an, float dist)
            {
                const float ts = 0.27, tb = 0.061;
                float3 alb = _PixTex.SampleGrad(sampler_PixTex, float3(uv * ts, layer), float3(gx * ts, 0), float3(gy * ts, 0)).rgb;
                float2 r2 = float2(0.8 * uv.x + 0.6 * uv.y, 0.8 * uv.y - 0.6 * uv.x) * tb, g2x = float2(0.8 * gx.x + 0.6 * gx.y, 0.8 * gx.y - 0.6 * gx.x) * tb, g2y = float2(0.8 * gy.x + 0.6 * gy.y, 0.8 * gy.y - 0.6 * gy.x) * tb;
                float3 big = _PixTex.SampleGrad(sampler_PixTex, float3(r2, layer), float3(g2x, 0), float3(g2y, 0)).rgb, avg = _PixTex.SampleLevel(sampler_PixTex, float3(0.5, 0.5, layer), 8).rgb;
                float farT = saturate((dist - 25) / 130); alb = lerp(alb, big, farT * 0.65) * lerp(1, dot(big, float3(0.3, 0.59, 0.11)) / max(dot(avg, float3(0.3, 0.59, 0.11)), 0.02), 0.55 - 0.3 * farT);
                if (layer == 3) { float wv = VNoise(wp.xz * 0.018) * 5 + VNoise(wp.xz * 0.11); float st = VNoise(float2(wp.y * 0.42 + wv, 3.1)) * 0.6 + VNoise(float2(wp.y * 1.7 + wv * 2, 8.7)) * 0.4; alb *= lerp(1, 0.62 + 0.72 * st, saturate(1.25 - an.y)); alb *= lerp(float3(1, 1, 1), lerp(float3(1.10, 1.0, 0.88), float3(0.92, 0.98, 1.06), VNoise(wp.xz * 0.006)), 0.8); }
                if (layer == 4) alb *= lerp(float3(0.56, 0.61, 0.70), float3(0.74, 0.77, 0.82), VNoise(wp.xz * 0.045) * 0.55 + VNoise(wp.xz * 0.012 + 7) * 0.45);
                if (layer < 0.5) alb *= lerp(float3(1.12, 1.02, 0.80), float3(0.90, 1.0, 0.98), VNoise(wp.xz * 0.021) * 0.6 + VNoise(wp.xz * 0.0065) * 0.4);
                float value=dot(alb,float3(.27,.62,.11));
                float3 earth=lerp(value.xxx,alb,.76);
                return earth*(layer<.5 ? float3(.83,.76,.84) : float3(.96,.95,.94));
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                // 材質交界：用連續雜訊讓邊緣自然蜿蜒，再依貼圖高低互相咬合（雪填進低處、草尖露出來），不會出現方格
                float e1 = VNoise(i.wp.xz * 0.9), e2 = VNoise(i.wp.xz * 2.7 + 5.3), e3 = VNoise(i.wp.xz * 7.1 + 1.7); float j = e1 * 0.16 + e2 * 0.10 + e3 * 0.06;
                float q1 = 0.36 + j, q2 = -9; float layer = 0, layer2 = 0;
                #define TRY(w, l) { float q = (w); if (q > q1) { q2 = q1; layer2 = layer; q1 = q; layer = l; } else if (q > q2) { q2 = q; layer2 = l; } }
                float stp = n.y + (VNoise(i.wp.xz * 0.35) - 0.5) * 0.16 + (e2 - 0.5) * 0.06;
                float soft = max(q1, max(i.w1.x, i.w0.x)); // 陡坡露出岩壁：草、雪、泥都掛不住
                float rockW = max(i.w0.z, max(soft + (0.70 - stp) * 5, i.w0.w + (0.64 - stp) * 5));
                TRY(i.w1.x, 5) TRY(i.w1.y, 6) TRY(i.w0.y, 2) TRY(i.w1.z, 7) TRY(i.w0.x, 1) TRY(i.w0.w, 4) TRY(rockW, 3) TRY(i.w1.w, 8)
                float3 an = abs(n);
                float3 dx = ddx(i.wp), dy = ddy(i.wp);
                float2 uv = i.wp.xz, gx = dx.xz, gy = dy.xz; float3 T = float3(1, 0, 0), B = float3(0, 0, 1);
                if (an.y < 0.62) { if (an.x > an.z) { uv = i.wp.zy; gx = dx.zy; gy = dy.zy; T = float3(0, 0, 1); B = float3(0, 1, 0); } else { uv = i.wp.xy; gx = dx.xy; gy = dy.xy; B = float3(0, 1, 0); } }
                const float ts = 0.27; float dist = distance(i.wp, _WorldSpaceCameraPos);
                float3 alb = LayerAlb(layer, uv, gx, gy, i.wp, an, dist);
                float4 mt = _PixMat.SampleGrad(sampler_PixMat, float3(uv * ts, layer), float3(gx * ts, 0), float3(gy * ts, 0));
                float stoneWeight=layer==8 ? 1 : 0;
                float stoneHeight=mt.a;
                [branch] if (q1 - q2 < 0.24 && layer2 != layer)
                {
                    float3 al2 = LayerAlb(layer2, uv, gx, gy, i.wp, an, dist); float4 mt2 = _PixMat.SampleGrad(sampler_PixMat, float3(uv * ts, layer2), float3(gx * ts, 0), float3(gy * ts, 0));
                    const float3 lm = float3(0.3, 0.59, 0.11); float h1 = dot(alb, lm) / max(0.02, dot(_PixTex.SampleLevel(sampler_PixTex, float3(0.5, 0.5, layer), 8).rgb, lm)), h2 = dot(al2, lm) / max(0.02, dot(_PixTex.SampleLevel(sampler_PixTex, float3(0.5, 0.5, layer2), 8).rgb, lm));
                    float k = 0.5 - 0.5 * smoothstep(0, 0.13, q1 - q2 + clamp(h1 - h2, -0.8, 0.8) * 0.10); if (q1 - q2 + clamp(h1 - h2, -0.8, 0.8) * 0.10 < 0) k = 0.5 + 0.5 * smoothstep(0, 0.13, -(q1 - q2 + clamp(h1 - h2, -0.8, 0.8) * 0.10));
                    if(layer2==8){stoneHeight=mt2.a;stoneWeight=k;}
                    else stoneWeight*=1-k;
                    alb = lerp(alb, al2, k); mt = lerp(mt, mt2, k);
                }
                // 遠望的田野：不規則的地塊，各有深淺與犁溝，邊界是深色樹籬
                if (layer < 0.5 && i.ex.x < 0.3 && n.y > 0.93 && i.wp.y > 4)
                {
                    float fa = saturate((dist - 170) / 260) * smoothstep(0.42, 0.52, VNoise(i.wp.xz * 0.0021 + 11)) * smoothstep(150, 90, i.wp.y);
                    if (fa > 0.01)
                    {
                        float2 fp = i.wp.xz + (float2(VNoise(i.wp.xz * 0.008), VNoise(i.wp.xz * 0.008 + 31)) - 0.5) * 46; fp = float2(0.94 * fp.x + 0.34 * fp.y, 0.94 * fp.y - 0.34 * fp.x) / float2(96, 64); fp.x += 0.5 * fmod(abs(floor(fp.y)), 2); float2 id = floor(fp), fr = frac(fp); float hs = Hash21(id * 1.7 + 3.3), ft = Hash21(id * 2.9 + 8.1);
                        float3 fcol = hs < 0.24 ? float3(1.75, 1.32, 0.72) : hs < 0.40 ? float3(1.12, 0.78, 0.62) : hs < 0.62 ? float3(1.22, 1.16, 0.70) : hs < 0.8 ? float3(0.80, 1.02, 0.72) : float3(0.98, 1.0, 0.86);
                        float row = sin((ft < 0.5 ? fp.x * 96 : fp.y * 64) * 1.1) * 0.07 * saturate(1 - (dist - 300) / 700); float ed = min(min(fr.x, 1 - fr.x) * 96, min(fr.y, 1 - fr.y) * 64);
                        alb = lerp(alb, alb * fcol * (1 + row), fa); alb *= 1 - 0.55 * fa * step(ed, 2.6 + dist * 0.0016);
                    }
                }
                if(layer<.5 && dist<420){
                    float2 wind=WindField(i.wp.xz);
                    float w=smoothstep(16,88,dist)*(1-smoothstep(122,415,dist));
                    alb*=1+w*(.063*wind.y+.049*sin(dot(i.wp.xz,float2(.16,.086))-_PixTime*.64));
                }
                alb *= 0.84 + 0.32 * i.ex.y;
                // 遠處以深色代表森林
                float farK = saturate((dist - 500) / 500) * step(0.35, i.ex.x + (VNoise(i.wp.xz / 14) - 0.5) * 0.5);
                float3 fc = layer == 5 ? float3(0.62, 0.32, 0.16) : layer == 4 ? float3(0.42, 0.52, 0.52) : float3(0.23, 0.42, 0.24);
                alb = lerp(alb, fc * 0.82, farK * 0.8);
                float wet = smoothstep(0.7, -0.2, i.wp.y);
                alb *= 1 - wet * 0.3;
                Surf s; s.matte = 0; s.fuzz = 0; s.hide = 0; s.alb = alb; s.gloss = lerp(mt.b, 0.7, wet); s.metal = 0; s.thin = 0;
                float2 nm = (mt.rg * 2 - 1);
                if(layer==4){
                    // Soft snow ridges catch the low sun. Glints fade with pixel footprint.
                    float ridge=saturate(length(nm)*2.4);
                    s.alb*=lerp(float3(1,.997,.99),float3(.81,.88,.99),ridge);
                    s.gloss=lerp(.44,.19,ridge);
                    s.thin=.105;
                    nm*=.66;
                }
                float closeDetail=_FinishStrength*(1-smoothstep(5,32,dist));
                [branch] if(closeDetail>0){
                    float2 fine=uv.yx*float2(-.92,.92);
                    float4 grain=_PixMat.SampleGrad(sampler_PixMat,float3(fine,layer),
                        float3(gx.yx*float2(-.92,.92),0),float3(gy.yx*float2(-.92,.92),0));
                    nm+=(grain.gr*2-1)*float2(1,-1)*(.34*closeDetail);
                    float pits=saturate(length(grain.rg-.5)*3.5);
                    s.alb*=1+(.035-.12*pits)*closeDetail;
                    s.gloss=lerp(s.gloss,saturate(grain.b-.09*pits),.3*closeDetail*(1-wet));
                }
                s.n = normalize(n + T * nm.x + B * nm.y);
                if (i.wp.y > 0.3) ApplyWetDetail(s, n, i.wp, stoneWeight*(1-smoothstep(12,43,dist)),stoneHeight);
                float sh = PixShadow(i.wp);
                float cs = CloudShade(i.wp);
                float3 c = Shade(s, i.wp, sh, i.pos.xy, cs);
                // 水底波光
                if (i.wp.y < 0)
                {
                    float2 q = i.wp.xz; float tt = _PixTime * 0.7;
                    float k1 = abs(VNoise(q * 0.9 + tt * float2(0.6, 0.3)) - 0.5), k2 = abs(VNoise(q * 1.1 - tt * float2(0.4, 0.5) + 7) - 0.5);
                    float ca = pow(saturate(1 - (k1 + k2) * 2.6), 3);
                    c += alb * _SunColor.rgb * ca * 1.6 * sh * cs * saturate(-i.wp.y * 1.5) * exp(i.wp.y * 0.3);
                }
                return float4(PixFogApply(c, i.wp), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0
            #include "PixelCommon.cginc"
                        struct v2f { float4 pos : SV_POSITION; };
            struct appdata_shadow { float4 vertex : POSITION; float3 normal : NORMAL; };
            v2f vert(appdata_shadow v)
            {
                v2f o;
                float3 wp = mul(GetObjectToWorldMatrix(), v.vertex).xyz;
                float3 n = SafeN(mul((float3x3)GetObjectToWorldMatrix(), v.normal), float3(0,1,0));
                wp += n * 0.04 + _SunDirW.xyz * 0.06;
                o.pos = UnityWorldToClipPos(wp);
                #if UNITY_REVERSED_Z
                o.pos.z = min(o.pos.z, o.pos.w * UNITY_NEAR_CLIP_VALUE);
                #else
                o.pos.z = max(o.pos.z, o.pos.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                return o;
            }
            float4 frag(v2f i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
