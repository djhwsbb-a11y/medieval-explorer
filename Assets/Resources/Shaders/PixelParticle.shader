Shader "Medieval/PixelParticle"
{
    // _Shape: 0 純色 1 煙塵 2 雪花 3 水滴 4 絲線 5 漣漪環 6 水冠 7 落葉 8 星芒 9 衝擊環 10 血跡 11 血滴 12 血柱
    Properties { _Shape ("Shape", Float) = 0 _Px ("Pixels", Float) = 16 _Lit ("Lit", Float) = 0 _Src ("Src", Float) = 5 _Dst ("Dst", Float) = 10 _Off ("Offset", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite Off Offset [_Off], [_Off]
            Blend [_Src] [_Dst]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0
            #include "PixelCommon.cginc"
            float _Shape, _Px, _Lit;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            struct a { float4 v : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float4 sp : TEXCOORD1; };
            v2f vert(a i) { v2f o; o.pos = UnityObjectToClipPos(i.v); o.c = i.c; o.uv = i.uv; o.sp = PixScreenPos(o.pos); o.sp.z = -UnityObjectToViewPos(i.v).z; return o; }
            float Line(float2 p, float2 a, float2 b) { float2 d = b - a; return length(p - a - d * saturate(dot(p - a, d) / dot(d, d))); }
            float4 frag(v2f i) : SV_Target
            {
                if (_Shape < 0.5) return i.c;
                float fw = max(fwidth(i.uv.x), fwidth(i.uv.y)); float n = min(_Px, 1 / max(fw, 1e-4)); float2 uv = (floor(i.uv * n) + 0.5) / n; float2 p = uv * 2 - 1; float r = length(p); float al = 0; float3 c = i.c.rgb; int s = (int)(_Shape + 0.5);
                if (s == 1) { float q = VNoise(uv * 4.3 + i.c.rg * 37) * 0.55 + VNoise(uv * 9.1 + 3) * 0.25; al = smoothstep(1.0, 0.25, r + q - 0.32); float3 nn = float3(p, sqrt(saturate(1 - r * r)) + 0.2); c *= 0.72 + 0.42 * saturate(nn.y * 0.6 + 0.45 + (q - 0.4) * 0.6); }
                else if (s == 2)
                {
                    float ag = atan2(p.y, p.x); ag = abs(frac(ag / 1.0471976 + 0.5) - 0.5) * 1.0471976; float2 k = float2(cos(ag), sin(ag)) * r; float w = 0.055 + fw * 0.8;
                    float d = Line(k, float2(0, 0), float2(0.95, 0)); d = min(d, Line(k, float2(0.36, 0), float2(0.52, 0.27))); d = min(d, Line(k, float2(0.60, 0), float2(0.74, 0.24))); d = min(d, Line(k, float2(0.80, 0), float2(0.88, 0.13))); d = min(d, abs(k.x - 0.20));
                    al = lerp(smoothstep(w, w * 0.35, d), smoothstep(0.95, 0.2, r) * 0.9, saturate(fw * 9 - 0.5));
                }
                else if (s == 3) { float rim = smoothstep(0.45, 0.88, r); al = smoothstep(1, 0.86, r) * lerp(0.42, 0.95, rim); c = lerp(c * 0.80, c * 1.15, rim); float hl = smoothstep(0.30, 0.12, length(p - float2(-0.32, 0.38))), lo = smoothstep(0.45, 0.2, length(p - float2(0.22, -0.42))); c += hl * 1.3 + lo * 0.35; al = max(al, hl); }
                else if (s == 4) { p = i.uv * 2 - 1; al = pow(saturate(1 - p.x * p.x), 2) * pow(saturate(1 - p.y * p.y), 2); }
                else if (s == 5) { p = i.uv * 2 - 1; r = length(p); float g = smoothstep(0.11, 0.0, abs(r - 0.84)) + 0.55 * smoothstep(0.09, 0.0, abs(r - 0.56)) + 0.25 * smoothstep(0.08, 0, abs(r - 0.32)); al = g * (0.75 + 0.25 * sin(atan2(p.y, p.x) * 5)); }
                else if (s == 6) { float x = p.x, y = uv.y; float k = floor((x + 1) * 5); float hx = 0.35 + 0.6 * Hash21(float2(k, floor(i.c.r * 91))); float sp = 1 - abs(frac((x + 1) * 5) * 2 - 1); float cr = hx * (0.45 + 0.55 * abs(x)); al = step(y, cr * (0.55 + 0.45 * sp)) * smoothstep(1.02, 0.86, abs(x)) * (0.45 + 0.5 * y / max(cr, 0.05)); al = max(al, smoothstep(0.10, 0.03, length(float2(frac((x + 1) * 5) - 0.5, (y - cr - 0.08) * 2.4)) * 0.6)); }
                else if (s == 7) { float w = 0.44 * (1 - p.x * p.x) * (1 - 0.3 * p.x); al = step(abs(p.y), w); c *= 0.78 + 0.35 * step(0, p.y) - 0.30 * step(abs(p.y), 0.06) - 0.16 * step(0.82, frac((p.x + abs(p.y) * 0.8) * 3)); }
                else if (s == 8) { p = i.uv * 2 - 1; r = length(p); float st = saturate(0.05 / (abs(p.x) * 6 * abs(p.y) * 6 + 0.045)) * saturate(1 - r); al = saturate(st + pow(saturate(1 - r), 3) * 0.9); }
                else if (s == 10)
                {
                    float sd = i.c.b * 57, dry = i.c.r; float2 dv = p / max(r, 1e-3); float ed = 0.40 + 0.30 * (VNoise(dv * 1.6 + sd) - 0.5) + lerp(0.42, 0.10, i.c.g) * pow(VNoise(dv * 4.6 + sd * 1.7), 2.2) + 0.10 * (VNoise(p * 6 + sd) - 0.5); ed += i.c.g * 0.22; al = smoothstep(ed + 0.03, ed - 0.03, r); float bd = al;
                    [unroll] for (int k = 0; k < 7; k++) { float h = Hash21(float2(k, floor(i.c.b * 997))), h2 = Hash21(float2(k + 9, floor(i.c.b * 613))); float an = h * 6.283; al = max(al, smoothstep(0, 0.025, (0.03 + 0.06 * h2 * h2) - length(p - float2(cos(an), sin(an)) * (0.58 + 0.34 * h2)))); }
                    float th = saturate((ed - r) * 3.2) * bd; c = lerp(lerp(float3(0.32, 0.016, 0.012), float3(0.17, 0.008, 0.008), th), float3(0.115, 0.018, 0.014), dry * 0.85); c += (1 - dry) * th * smoothstep(0.60, 0.95, VNoise(p * 7 + sd * 3)) * float3(0.13, 0.09, 0.09); al *= lerp(0.94, 0.82, dry);
                }
                else if (s == 13) { float sd = i.c.r * 91 + i.c.g * 57; float m = 0; [unroll] for (int k = 0; k < 4; k++) { float an = (k + 0.7 * Hash21(float2(k, floor(sd * 7)))) * 1.5708; m = max(m, dot(p, float2(cos(an), sin(an))) / lerp(0.28, 0.85, Hash21(float2(k + 5, floor(sd * 7))))); } al = step(m, 1); c *= 0.62 + 0.55 * step(0, dot(p, float2(0.5, 0.86))) + 0.25 * step(0.82, m); }
                else if (s == 11) { al = smoothstep(1, 0.78, r); c *= 0.72 + 0.55 * smoothstep(0.9, 0.1, r); c += smoothstep(0.30, 0.10, length(p - float2(-0.30, 0.34))) * float3(0.16, 0.10, 0.10); }
                else if (s == 12) { float q = VNoise(float2(p.x * 2.6 + i.c.r * 91, p.y * 1.7 + i.c.r * 53)) * 0.65 + VNoise(float2(p.x * 7 + i.c.r * 37, p.y * 4)) * 0.35; float w = (1 - p.x * p.x) * (0.55 + 0.45 * q); al = smoothstep(0.0, 0.16, w - abs(p.y)) * smoothstep(0.24, 0.42, q + 0.22 * (1 - abs(p.x))); c *= 0.75 + 0.7 * smoothstep(0.55, 0.8, q); }
                else { p = i.uv * 2 - 1; r = length(p); al = smoothstep(0.16, 0.0, abs(r - 0.80)) * (0.7 + 0.3 * VNoise(float2(atan2(p.y, p.x) * 6, 1))) + 0.18 * smoothstep(0.8, 0.2, r); }
                al *= i.c.a; if (al < 0.01) discard;
                if (_Lit > 0.5) { float lu = dot(_AmbSky.rgb, 0.3333) * 0.9 + dot(_SunColor.rgb, 0.3333) * 0.42 * saturate(_SunDirW.y + 0.35); c *= lerp(0.16, 1.15, saturate(lu)) ; }
                // 靠近地面或牆面時淡出，不會切出硬邊
                if (s == 1 || s == 8 || s == 9) { float d = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.sp))); al *= saturate((d - i.sp.z) * (s == 1 ? 3 : 8) + 0.05); }
                return float4(c, al);
            }
            ENDHLSL
        }
    }
}
