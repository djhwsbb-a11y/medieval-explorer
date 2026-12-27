Shader "Hidden/Medieval/PixelPost"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    HLSLINCLUDE
    #include "PixelCommon.cginc"
    sampler2D _MainTex; float4 _MainTex_TexelSize;
    struct v2f_img { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    v2f_img vert_img(float4 v : POSITION, float2 uv : TEXCOORD0)
    {
        v2f_img o; o.pos = float4(v.xy * 2 - 1, 0, 1); o.uv = uv;
        #if UNITY_UV_STARTS_AT_TOP
        // D3D: raster coordinates start at the top. Keep every blit (including
        // the reduced depth, AO and cloud passes) in the source RT orientation.
        o.pos.y = -o.pos.y;
        if (_MainTex_TexelSize.y < 0) o.uv.y = 1 - o.uv.y;
        #endif
        return o;
    }
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    sampler2D _AOTex, _BloomTex, _RayTex, _VolTex; float4 _VolTex_TexelSize; float _VolOn, _MistOn; float4 _VolColor;
    float _AOSamples; float4 _AOSize; sampler2D _SkyBank; float _ShowBank, _CloudEyeY;
    float2 _Tan;
    float4 _SunUV;   // xy 位置, z 強度, w 長寬比
    float4 _RayColor, _RayColorDir;
    float2 _BlurDir;
    float _Outline, _Levels, _PixelSize, _Underwater, _AOStrength, _Bloom, _Wet;
    float3 Src(float2 uv) { return Finite(tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb, 0); }
    float D(float2 uv) { return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0))); }
    float3 VP(float2 uv) { float d = D(uv); return float3((uv * 2 - 1) * _Tan * d, d); }
    ENDHLSL
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        // 0 環境遮蔽
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 4.0
            float4 frag(v2f_img i) : SV_Target
            {
                float2 e = _MainTex_TexelSize.xy;
                float3 p = VP(i.uv);
                if (p.z > 260) return 1;
                float3 r = VP(i.uv + float2(e.x, 0)) - p, l = p - VP(i.uv - float2(e.x, 0));
                float3 u = VP(i.uv + float2(0, e.y)) - p, b = p - VP(i.uv - float2(0, e.y));
                float3 dx = abs(r.z) < abs(l.z) ? r : l, dy = abs(u.z) < abs(b.z) ? u : b;
                float3 n = SafeN(cross(dy, dx), float3(0, 0, -1));
                if (dot(n, p) > 0) n = -n;
                float rad = 1.3;
                float ang = Bayer(i.uv / e) * 6.2832;
                float occ = 0;
                [loop] for (int k = 0; k < (int)_AOSamples; k++)
                {
                    float t = (k + 0.6) / _AOSamples;
                    t = lerp(t, t*t, .45);
                    float a = ang + k * 2.39996;
                    float2 o = float2(cos(a), sin(a)) * min(0.09, rad * t / (p.z * 2 * _Tan.y)) * float2(_Tan.y / _Tan.x, 1);
                    float3 v = VP(i.uv + o) - p;
                    float len = length(v) + 1e-4;
                    occ += saturate(dot(n, v) / len - 0.12) * saturate(1.6 - len / rad);
                }
                float ao = saturate(1 - occ / _AOSamples * 2.3);
                return lerp(ao, 1, saturate((p.z - 120) / 140));
            }
            ENDHLSL
        }
        // 1 亮部擷取
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 4.0
            float4 frag(v2f_img i) : SV_Target
            {
                float3 c = 0; float2 e = _MainTex_TexelSize.xy;
                c += Src(i.uv + e * float2(1, 1)) + Src(i.uv + e * float2(-1, 1));
                c += Src(i.uv + e * float2(1, -1)) + Src(i.uv + e * float2(-1, -1));
                c *= 0.25;
                float l = max(c.r, max(c.g, c.b));
                return float4(c * (smoothstep(.78,1.62,l)/(1+.225*l)), 1);
            }
            ENDHLSL
        }
        // 2 模糊
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 4.0
            float4 frag(v2f_img i) : SV_Target
            {
                float2 e = _MainTex_TexelSize.xy * _BlurDir;
                float3 c = tex2D(_MainTex, i.uv).rgb * 0.204;
                c += (tex2D(_MainTex, i.uv + e * 1.41).rgb + tex2D(_MainTex, i.uv - e * 1.41).rgb) * 0.304;
                c += (tex2D(_MainTex, i.uv + e * 3.29).rgb + tex2D(_MainTex, i.uv - e * 3.29).rgb) * 0.094;
                return float4(c, 1);
            }
            ENDHLSL
        }
        // 3 陽光遮罩
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 4.0
            float4 frag(v2f_img i) : SV_Target
            {
                float d = Linear01Depth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv));
                float2 q = (i.uv - _SunUV.xy) * float2(_SunUV.w, 1);
                float g = saturate(1 - length(q) / 0.75);
                float l = dot(Src(i.uv), float3(0.3, 0.59, 0.11));
                return step(0.98, d) * g * g * smoothstep(0.45, 0.95, l);
            }
            ENDHLSL
        }
        // 4 放射狀光束
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 4.0
            float4 frag(v2f_img i) : SV_Target
            {
                float2 dv = (_SunUV.xy - i.uv) * _BlurDir.x / 14.0;
                float2 uv = i.uv + dv * Bayer(i.uv * _MainTex_TexelSize.zw);
                float s = 0, w = 1, tw = 0;
                for (int k = 0; k < 14; k++) { s += tex2Dlod(_MainTex, float4(uv, 0, 0)).r * w; tw += w; w *= 0.96; uv += dv; }
                return s / tw;
            }
            ENDHLSL
        }
        // 5 合成、描邊、調色、抖色
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 4.0
            float4 _GrA, _GrS, _GrH, _GrL, _GrV; // 風格濾鏡 x 飽和 y 對比 z 保留紅色 w 強度；暗部、亮部色調；抬黑；x 暗角 y 顆粒
            float3 Grade(float3 c)
            {
                float l = dot(c, float3(0.3, 0.59, 0.11)); float red = saturate((c.r - max(c.g, c.b)) * 2.6);
                float3 g = lerp(l.xxx, c, lerp(_GrA.x, 1.12, red * _GrA.z)); g = (g - 0.40) * _GrA.y + 0.40;
                g = g * lerp(_GrS.rgb, _GrH.rgb, smoothstep(0, 0.8, l)) + _GrL.rgb * (1 - l); return lerp(c, saturate(g), _GrA.w);
            }
            float _LensRain; float4 _LensGore; // x 血量 y 種子 z 已過秒數
            // 濺在鏡頭上的血：大小不一的不規則血點，集中在畫面邊緣，慢慢往下流。xy 折射, z 濃度
            float3 Gore(float2 p, float2 uv, float n, float am, float off)
            {
                p = p * n + off; float2 id = floor(p), f = frac(p) - 0.5; float s = _LensGore.y + off, h = Hash21(id + s), h2 = Hash21(id * 1.7 + s + 5), h3 = Hash21(id * 2.9 + s + 11); float2 cu = (id + 0.5 - off) / n; cu.x *= _MainTex_TexelSize.w * _MainTex_TexelSize.x; float w = smoothstep(0.30, 0.68, length(cu - 0.5)); float rr = lerp(0.07, 0.30, h2 * h2) * step(h, am * w);
                if (rr < 0.02) return 0; float2 d = f - (float2(h2, h3) - 0.5) * 0.36; float ns = VNoise(p * 5 + s) - 0.5, n2 = VNoise(p * 15 + s) - 0.5; float l = length(d) * (1 + 0.9 * ns + 0.45 * n2); float m = smoothstep(rr, rr * 0.82, l);
                float len = rr * 0.6 + (0.10 + 0.55 * h3) * step(0.17, rr) * (1 - exp(-_LensGore.z * (0.25 + 0.5 * h))); float dx = abs(d.x - ns * 0.05), y = -d.y; float dr = smoothstep(rr * 0.26, rr * 0.15, dx * (1 + 0.5 * step(len * 0.9, y))) * step(0, y) * smoothstep(len, len - 0.03, y); m = max(m, dr * 0.92); return float3(d / rr * m * 0.5, m * (0.72 + 0.5 * smoothstep(rr, rr * 0.3, l)));
            }
            // 停在鏡頭上的水珠：xy 折射位移, z 遮罩, w 高光
            float4 Beads(float2 p, float n, float am, float off)
            {
                p *= n; float2 id = floor(p), f = frac(p) - 0.5; float h = Hash21(id + off), h2 = Hash21(id * 1.7 + off + 5), h3 = Hash21(id * 2.9 + off + 11); float t = frac(_PixTime * (0.035 + 0.05 * h2) + h3); float on = step(h, am) * smoothstep(0, 0.03, t) * smoothstep(1, 0.55, t); float rr = lerp(0.08, 0.27, h2 * h2) * on; float2 d = f - (float2(h2, h3) - 0.5) * 0.45; d.y *= d.y > 0 ? 0.62 : 1.05; d += (float2(VNoise(p * 4 + off), VNoise(p * 4 + off + 9)) - 0.5) * 0.16; float l = length(d); float m = smoothstep(max(rr,.001), max(rr,.001) * 0.72, l) * step(0.02, rr); float2 nn = d / max(rr, 0.02);
                return float4(nn * m, m, m * smoothstep(0.26, 0.08, length(nn - float2(-0.35, 0.42))));
            }
            // 沿著鏡頭滑下的水珠與水痕
            float4 Runs(float2 p, float n, float am, float off)
            {
                float2 q = float2(p.x * n, p.y); float id = floor(q.x); float h = Hash21(float2(id, off)), h2 = Hash21(float2(id, off + 7)); float tm = _PixTime * (0.05 + 0.10 * h2) + h * 9; float cy = floor(tm); float on = step(Hash21(float2(id, cy + off)), am * 0.75); float t = frac(tm); t = t + 0.045 * sin(t * 31 + h * 6); float y = 1.12 - t * 1.32; float wob = (VNoise(float2(p.y * 7 + id, off)) - 0.5) * 0.55; float x = frac(q.x) - 0.5 - (h2 - 0.5) * 0.3 - wob * 0.45; float2 d = float2(x / n, p.y - y); float R = 0.016 + 0.010 * h; float2 nn = d / float2(R, R * 1.35); float m = smoothstep(1, 0.72, length(nn)) * on;
                float tw = R * 0.42 * saturate(1 - (p.y - y) * 2.2); float tr = step(0, d.y) * smoothstep(max(tw,.001), max(tw,.001) * 0.4, abs(d.x)) * saturate(1 - d.y * 1.9) * on * step(0.35, VNoise(float2(id * 7, p.y * 46))) * step(0.001, tw); float2 o = nn * m + float2(d.x / max(tw, 0.002), 0) * tr * 0.45 * (1 - m); return float4(o, max(m, tr * 0.7), m * smoothstep(0.42, 0.1, length(nn - float2(-0.3, 0.45))));
            }
            float4 frag(v2f_img i) : SV_Target
            {
                // 像素模式將後製對齊同一格中心，介面仍以輸出解析度繪製。
                float2 grid=ceil(_MainTex_TexelSize.zw/_PixelSize);
                i.uv=(floor(i.uv*grid)+.5)/grid;
                float2 uv = i.uv; float4 lens = 0; if (_LensRain > 0.01) { float2 lp = float2(uv.x * _MainTex_TexelSize.z * _MainTex_TexelSize.y, uv.y); lens = Beads(lp, 6, _LensRain * 0.15, 0) + Beads(lp + 3.3, 12, _LensRain * 0.15, 23) * float4(0.7, 0.7, 0.7, 0.8) + Runs(lp, 5.5, _LensRain * 0.55, 3) + Runs(lp + 0.37, 9, _LensRain * 0.35, 19); uv = clamp(uv - lens.xy * 0.055, 0.002, 0.998); }
                float gm = 0; if (_LensGore.x > 0.01) { float2 gp = float2(i.uv.x * _MainTex_TexelSize.z * _MainTex_TexelSize.y, i.uv.y); float3 g1 = Gore(gp, i.uv, 3.1, _LensGore.x * 0.60, 0), g2 = Gore(gp, i.uv, 7.3, _LensGore.x * 0.42, 13.7), g3 = Gore(gp, i.uv, 17, _LensGore.x * 0.30, 31.1); gm = max(max(g1.z, g2.z), g3.z) * saturate(_LensGore.x * 2.6); uv = clamp(uv - (g1.xy + g2.xy) * 0.012, 0.002, 0.998); }
                float2 e = _MainTex_TexelSize.xy;
                float4 src = tex2D(_MainTex, uv); float3 c = Good(src.rgb) ? src.rgb : (Src(uv + float2(e.x, 0)) + Src(uv - float2(e.x, 0)) + Src(uv + float2(0, e.y)) + Src(uv - float2(0, e.y))) * 0.25; float solid = src.a;
                float d = D(uv);
                float2 ex=float2(e.x,0), ey=float2(0,e.y);
                float4 dz=float4(D(uv+ex),D(uv-ex),D(uv+ey),D(uv-ey))-d;
                // 先比較各遮蔽格中心的深度，再混合，避免低解析度遮蔽跨過輪廓。
                [branch] if (_AOStrength>0){
                    float2 texel=uv*_AOSize.xy-.5;
                    float2 f=frac(texel);
                    float2 a=(floor(texel)+.5)*_AOSize.zw;
                    float2 b=a+_AOSize.zw;
                    a=clamp(a,.5*_AOSize.zw,1-.5*_AOSize.zw);
                    b=clamp(b,.5*_AOSize.zw,1-.5*_AOSize.zw);
                    float2 c01=float2(a.x,b.y), c10=float2(b.x,a.y);
                    float4 delta=float4(D(a),D(c10),D(c01),D(b))-d;
                    float4 weights=float4((1-f.x)*(1-f.y),f.x*(1-f.y),(1-f.x)*f.y,f.x*f.y);
                    weights*=saturate(1-abs(delta)/(.055+.018*d));
                    float4 taps=float4(tex2D(_AOTex,a).r,tex2D(_AOTex,c10).r,
                                       tex2D(_AOTex,c01).r,tex2D(_AOTex,b).r);
                    float ao=1-dot(1-taps,weights)/max(.01,dot(weights,1));
                    c *= 1 - float3(.58,.56,.44)*(1-ao)*_AOStrength;
                }
                float h=dz.x+dz.y, v=dz.z+dz.w;
                float th = 0.10 + d * 0.035;
                float edge = step(th, max(h, v)) * saturate(1 - d / 380) * _Outline * (0.18 + 0.82 * solid);
                c *= 1 - 0.45 * edge;
                float hi = step(0.02 + d * 0.004, max(h, v)) * (1 - step(th, max(h, v))) * saturate(1 - d / 45) * _Outline;
                c *= 1 + 0.10 * hi;
                c += tex2D(_BloomTex, uv).rgb * _Bloom;
                c += tex2D(_RayTex, uv).r * _RayColor.rgb * _SunUV.z;
                if (_MistOn > 0.5)
                {
                    float2 ve = _VolTex_TexelSize.xy; float4 mv = (tex2D(_VolTex, uv + ve * float2(1, 1)) + tex2D(_VolTex, uv + ve * float2(-1, 1)) + tex2D(_VolTex, uv + ve * float2(1, -1)) + tex2D(_VolTex, uv + ve * float2(-1, -1))) * 0.25;
                    c = lerp(c, _PixFogCol.rgb * (1.05 + _PixNight * 0.25), 0.56 * smoothstep(4,32,d) * (1 - exp(-max(0,mv.g)))); c += min(mv.b,.32) * float3(1.0, 0.56, 0.24) + min(mv.a,.12) * float3(0.55, 0.68, .82);
                }
                if (_VolOn > 0.5)
                {
                    float2 ve = _VolTex_TexelSize.xy;
                    float vo = (tex2D(_VolTex, uv + ve * float2(1, 1)).r + tex2D(_VolTex, uv + ve * float2(-1, 1)).r + tex2D(_VolTex, uv + ve * float2(1, -1)).r + tex2D(_VolTex, uv + ve * float2(-1, -1)).r) * 0.25;
                    float3 vd = normalize(float3((uv * 2 - 1) * _Tan, 1));
                    float ph = _VolColor.w + pow(saturate(dot(vd, _RayColorDir.xyz)), 4) * 1.6;
                    c += _VolColor.rgb * vo * ph;
                }
                float4 bank=tex2D(_SkyBank,uv);
                // Reject cloud upsample bleed on geometry in front of the lower cloud deck.
                float deck=max(abs(_CloudEyeY)-148,0);
                float layer=_ShowBank*smoothstep(max(.75,deck*.65),max(4,deck*.78),d);
                c=c*(1-bank.a*layer)+bank.rgb*layer;
                // 色調映射：只壓縮高光，保留中間調
                c *= 1.06;
                float3 over = max(c - 0.62, 0);
                c = min(c, 0.62) + 0.38 * (over / (over + 0.38));
                float shade=1.0-smoothstep(.06,.52,dot(c,float3(.26,.65,.09)));
                c += shade*c*(.10+.07*_PixNight);
                // 陰影偏冷、亮部偏暖
                float l0 = dot(c, float3(0.3, 0.59, 0.11));
                c *= lerp(float3(0.94, 0.98, 1.09), float3(1.045, 1.01, 0.95), smoothstep(0.08, 0.75, l0));
                float lum = dot(c, float3(0.3, 0.59, 0.11));
                // Muted daylight with warm emissive flame cores and readable night detail.
                float ember=smoothstep(.23,.60,c.r-c.b)*smoothstep(.46,.91,c.r);
                c = lerp(lum.xxx, c, lerp(.63 - _Wet*.09, .89, ember));
                float gr = saturate((c.g - max(c.r * 0.92, c.b)) * 2.6); c = lerp(c, lerp(lum.xxx, c, 0.80) * float3(0.97, 0.93, 0.95), gr); // 草木不要過於螢光
                c = saturate(c); c = lerp(c, c * c * (3 - 2 * c), 0.21);
                { float mk = saturate(lens.z); c = lerp(c, c * 1.06 + 0.015, mk); c *= 1 - 0.16 * mk * smoothstep(0.55, 1.0, length(lens.xy)); c += saturate(lens.w) * (0.10 + 0.35 * dot(_AmbSky.rgb, 0.333)); c = lerp(c, c * float3(0.42, 0.04, 0.035) + float3(0.10, 0.003, 0.003) * (0.35 + dot(_AmbSky.rgb, 0.333)), saturate(gm) * 0.92); }
                if (_GrA.w > 0.001) c = Grade(c);
                if (_GrV.y > 0.001) { float gn = Hash21(floor(i.uv * _MainTex_TexelSize.zw) + floor(frac(_PixTime * 0.37) * 911) * float2(1.7, 3.1)) - 0.5; c = saturate(c + gn * _GrV.y * (0.05 + 0.13 * (1 - dot(c, 0.3333)))); }
                float by = Bayer(i.uv * _MainTex_TexelSize.zw) - 0.5;
                c = floor(c * _Levels + 0.5 + by * 0.6) / _Levels;
                float2 q = i.uv - 0.5;
                c *= saturate(1 - dot(q, q) * (0.32 + 1.5 * _GrV.x));
                if (_Underwater > 0.5) c = lerp(c, float3(0.12, 0.38, 0.5), 0.45);
                return float4(c, 1);
            }
            ENDHLSL
        }

        // 6. Sunlit, wind-advected cloud fields.
        // Integrate world-space cumulus cells between cloud base and top.
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment cloud
            #pragma target 4.0
            sampler3D _Wisps;
            float4 _Bank, _CloudAnchor;
            float4 _ViewFront, _ViewX, _ViewY;
            int _Samples;
            half4 cloud(v2f_img i):SV_Target
            {
                float2 ndc=i.uv*2-1;
                float3 ray=_ViewFront.xyz+_ViewX.xyz*ndc.x+_ViewY.xyz*ndc.y;
                float depth=D(i.uv)*length(ray);
                ray=normalize(ray);
                float3 rel=_WorldSpaceCameraPos-_CloudAnchor.xyz;
                float dy=abs(ray.y)<.00001 ? (ray.y>=0?.00001:-.00001) : ray.y;
                float t0=(-148-rel.y)/dy,t1=(148-rel.y)/dy;
                float start=max(0,min(t0,t1));
                float stop=min(min(depth,3900),max(t0,t1));
                if(stop<=start)return 0;
                float3 dir=_SunDirW.xyz;
                float3 color=0;
                float transmittance=1;
                float forwardLight=pow(saturate(dot(ray,dir)),6);
                // Move material in world space. Broad updrafts and drifting wisps
                // have different winds so a rider can fly through them.
                float3 offset=float3(_CloudWind.x,.88*_CloudWind.z,_CloudWind.y);
                float3 center=_Bank.xyz-_CloudAnchor.xyz;
                float3 upperWind=offset*float3(1.29,1.15,1.48);
                float3 lowerWind=offset*float3(.68,.61,.58);
                float jitter=.42+.16*frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711,.005837))));
                float lengthInCloud=stop-start;
                float warp=(1-smoothstep(0,210,start))*smoothstep(32,310,lengthInCloud)*.965;
                float invSteps=rcp((float)_Samples);
                float edge=start;
                [loop] for(int j=0;j<_Samples;j++){
                    // Quadratic sample spacing resolves the first metres around the
                    // wings, even when the ray travels a kilometre through the bank.
                    float f=(j+1)*invSteps;
                    float endT=start+lengthInCloud*lerp(f,f*f,warp);
                    float stride=endT-edge;
                    float t=edge+stride*jitter;
                    edge=endT;
                    float3 p=rel+ray*t;
                    // World-space fields keep travelling when the condensation zone shifts.
                    float3 wp=p;
                    // A co-moving humidity field divides the layer into independent
                    // cells. Orographic lift increases condensation only near the island.
                    float2 air=wp.xz-offset.xz*.86;
                    float2 cell=float2(dot(air,float2(.83,.56)),dot(air,float2(-.56,.83)))/float2(1420,1160);
                    float humidity=tex3Dlod(_Wisps,float4(cell,.41+_CloudWind.z*.0036,0)).r;
                    float2 island=wp.xz-center.xz;
                    float core=1-smoothstep(160,565,length(island));
                    float front=VNoise((wp.xz-offset.xz*.59)/784);
                    float wet=saturate((humidity*.76+front*.24-.454+.183*_Overcast)*3.68+.93*core);
                    wet=max(wet,.85*core);
                    if(wet<=.001)continue;
                    float3 u=(wp-upperWind)/float3(645,364,595);
                    float upper=tex3Dlod(_Wisps,float4(u,0)).r;
                    float lower=tex3Dlod(_Wisps,float4((wp-lowerWind)/float3(452,332,439),0)).r;
                    float3 eddy=(wp-offset)/float3(130,112,125);
                    float detail=tex3Dlod(_Wisps,float4(eddy,0)).r;
                    float height=p.y-center.y*core;
                    float layer=smoothstep(-55,41,height+(detail-.5)*28);
                    float big=lerp(lower,upper,layer);
                    float base=-65-22*wet+21*(lower-.5);
                    float top=base+28+wet*(48+upper*92)+core*22;
                    float envelope=smoothstep(base-14,base+26,height)*(1-smoothstep(top-42,top+14,height))
                                  *smoothstep(0,.29,wet)*(1-smoothstep(1850,3660,t));
                    float shell=saturate(min(top-height,height-base)/58);
                    float billows=big*.74+detail*.34+wet*.22+shell*.19-.763+core*.19;
                    float vapor=0;
                    [branch] if(t<155 && _Samples>10){
                        float3 drift=(wp-offset*.82)/float3(38,26,42);
                        float turbulence=tex3Dlod(_Wisps,float4(drift,0)).r-.5;
                        float fine=tex3Dlod(_Wisps,float4(drift*2.7+offset*.008,0)).r-.5;
                        vapor=(turbulence+.41*fine)*(1-smoothstep(38,155,t));
                        billows+=vapor*.71;
                    }
                    float rho=saturate(billows*1.83)*envelope;
                    if(rho<.001)continue;
                    float along=tex3Dlod(_Wisps,float4(u+dir*.083,0)).r;
                    float overhead=along;
                    [branch] if(_Samples>10){
                        float under=tex3Dlod(_Wisps,float4((wp-lowerWind)/float3(295,232,336)+dir*.13,0)).r;
                        along=lerp(under,along,layer);
                    }
                    // The sunward column darkens the underside of each moisture pocket.
                    float remain=saturate((top-height-dir.y*39)/100);
                    float occlusion=saturate(remain*.91+along*.64+overhead*.45-.58);
                    float diffuse=saturate(.37+.43*saturate((height-base)/max(1,top-base))+(big-along)*.8+.26*vapor);
                    float sunlight=exp2(-2.65*occlusion)*(1-.64*_Overcast);
                    float3 ambient=lerp(_AmbSky.rgb*.52,_PixFogCol.rgb*.89,diffuse);
                    float3 lum=ambient*(1-.27*occlusion)+_SunColor.rgb*sunlight*(.13+diffuse*.54+forwardLight*.44);
                    // Beer-Lambert integration. Fade the first two metres gradually so
                    // flight in first person preserves visibility of the saddle.
                    lum=lerp(lum,_PixFogCol.rgb,smoothstep(770,3220,t)*.68);
                    float extinction=lerp(.044,.071,smoothstep(8,57,t))*smoothstep(.42,3,t);
                    float opacity=1-exp(-extinction*stride*rho);
                    color+=transmittance*opacity*lum;
                    transmittance*=1-opacity;
                    if(transmittance<.009)break;
                }
                return half4(color,1-transmittance);
            }
            ENDHLSL
        }

    }
}
