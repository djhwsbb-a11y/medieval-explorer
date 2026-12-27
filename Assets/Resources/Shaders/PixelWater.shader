Shader "Medieval/PixelWater"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-50" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0
            #include "PixelCommon.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            sampler2D _ReflTex; float _ReflOn; float4 _Rip[48]; int _RipN; float _RainK;
            // 雨滴漣漪：每個格子輪流落下一滴，向外擴散
            float3 RainRing(float2 p, float cs, float off)
            {
                p /= cs; float2 id = floor(p); float3 o = 0; float h = Hash21(id + off); float t = frac(_PixTime * (0.9 + 0.5 * h) + h * 7); float2 c = float2(Hash21(id * 1.7 + off + 3), Hash21(id * 2.3 + off + 9)) * 0.5 + 0.25; float2 d = frac(p) - c; float r = length(d), R = t * 0.42; float a = smoothstep(0.055, 0.0, abs(r - R)) * (1 - t) * step(Hash21(id * 3.1 + off + floor(_PixTime * (0.9 + 0.5 * h) + h * 7)), _RainK); return float3(d / max(r, 0.01) * a, a);
            }
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float4 sp : TEXCOORD1; };
            v2f vert(float4 v : POSITION)
            {
                v2f o;
                o.wp = mul(GetObjectToWorldMatrix(), v).xyz;
                o.pos = UnityWorldToClipPos(o.wp);
                o.sp = PixScreenPos(o.pos);
                o.sp.z = -mul(UNITY_MATRIX_V, float4(o.wp, 1)).z;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float d = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.sp)));
                float3 v = i.wp - _WorldSpaceCameraPos;
                float dist = length(v);
                float thick = max(0, d - i.sp.z) * abs(v.y) / max(dist, 0.01) * 1.0;
                float2 q = i.wp.xz;
                float t = _PixTime;
                float2 swell=sin(float2(dot(q,float2(1.55,.87)),dot(q,float2(-.84,2.31)))+float2(1.2,1.55)*t);
                float2 chop=sin(q.yx*float2(7.4,6.2)+swell*1.5-t*2.2);
                float2 slope=(swell*.075+chop*.032*saturate(1-dist*.015))*(1+.32*_RainK);
                float w = VNoise(q * 0.45 + float2(t * 0.35, t * 0.12)) + VNoise(q * float2(0.9, 1.3) - float2(t * 0.22, t * 0.41));
                float3 rp = 0; float rf = 0; if (dist < 110)
                {
                    float2 wq = i.wp.xz;
                    [loop] for (int k = 0; k < _RipN; k++) { float4 rr = _Rip[k]; float2 dl = wq - rr.xy; float l = length(dl), R = 0.15 + rr.z * (1.1 + rr.w * 0.8), x = l - R; if (abs(x) > 1.4) continue; float am = min(rr.w, 1.6) * exp(-rr.z * 1.25) * exp(-x * x * 5.5); float s = sin(x * 11) + .28 * sin(x * 19 + rr.z); rp.xy += dl / max(l, 0.05) * s * am; rf += am * step(0.55, s) * saturate(rr.w * 1.4 - rr.z * 0.6); }
                    if (_RainK > 0.01) { float nk = saturate(1.3 - dist / 45); rp += (RainRing(i.wp.xz, 0.55, 0) + RainRing(i.wp.xz + 0.27, 0.42, 41) + RainRing(i.wp.xz * 0.9 + 3.1, 0.75, 83)) * nk; }
                }
                w += (rp.x + rp.y) * 0.9;
                float depth = 1-exp2(-thick*.48);
                float3 c = lerp(float3(.29,.49,.46), float3(.065,.18,.23), depth);
                float3 sky = lerp(_PixFogCol.rgb, _AmbSky.rgb * 1.5, 0.35);
                float day = 1 - _PixNight * 0.75;
                c = c * (_AmbSky.rgb * 0.75 + _SunColor.rgb * 0.55 * saturate(_SunDirW.y + 0.3));
                slope+=float2(.21,.14)*(w-1)+rp.xy*.42;
                slope*=saturate(1.15-dist/690);
                float3 normal=normalize(float3(slope.x,1,slope.y));
                float3 viewRay=v/max(dist,.001);
                float fres=pow(1-saturate(abs(dot(viewRay,normal))),4);
                // 把波面斜率轉入鏡頭方向，旋轉鏡頭時足跡仍向外推開倒影。
                float2 offset=mul((float3x3)UNITY_MATRIX_V,float3(slope.x,0,slope.y)).xy;
                float2 ruv=i.sp.xy/i.sp.w+offset*float2(.036,.065)*saturate(thick*2);
                float2 edge=min(ruv,1-ruv);
                float weight=_ReflOn*smoothstep(0,.04,min(edge.x,edge.y));
                float3 refl=lerp(sky,tex2Dlod(_ReflTex,float4(saturate(ruv),0,0)).rgb,weight);
                c=lerp(c,refl,.105+.86*fres);
                float nearK = saturate(1 - dist / 420);
                c += smoothstep(1.18, 1.55, w) * 0.08 * day * nearK;
                // 陽光碎波
                float3 r = reflect(viewRay, normal);
                float sp = pow(saturate(dot(r, _SunDirW.xyz)), 60);
                c += _SunColor.rgb * sp*(.38+1.17*sp)*(1-.82*_Overcast);
                c += (rp.z * 0.30 + max(0, rp.x + rp.y) * 0.16) * (0.25 + 0.75 * day); c = lerp(c, float3(0.93, 0.97, 1) * (0.35 + 0.65 * day), saturate(rf) * 0.7);
                // 岸邊泡沫
                float foam = step(thick, 0.22 + 0.30 * VNoise(q * 1.2 + t * 0.5)) + step(abs(thick - 1.0 - 0.35 * sin(t * 1.1 + q.x * 0.2)), 0.10) * step(0.5, VNoise(q * 0.8));
                foam *= smoothstep(1.8, 4.0, dist); // 自己泡在水裡的手腳旁邊不算岸邊
                c = lerp(c, float3(0.92, 0.97, 1) * (0.35 + 0.65 * day), saturate(foam) * nearK * 0.85);
                float a = lerp(.34,.96,max(depth,fres));
                a = max(a, saturate(foam));
                return float4(PixFogApply(c, i.wp), a);
            }
            ENDHLSL
        }
    }
}
