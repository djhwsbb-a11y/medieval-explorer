Shader "Hidden/Medieval/PixelVolume"
{
    // 體積光：沿視線取樣太陽的陰影貼圖，讓光束穿過樹葉與城門
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0
            #include "PixelCommon.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            UNITY_DECLARE_SHADOWMAP(_SunCascade);
            float4 _VCamPos, _VFwd, _VRight, _VUp; float4 _VRes; float _VDist; sampler2D _GroundH; float4 _MistP;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(uint id : SV_VertexID)
            {
                v2f o; o.uv = float2((id << 1) & 2, id & 2); o.pos = float4(o.uv * 2 - 1, 0, 1);
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y *= -1;
                #endif
                return o;
            }
            float SunAt(float3 wp)
            {
                float3 c0 = wp - unity_ShadowSplitSpheres[0].xyz, c1 = wp - unity_ShadowSplitSpheres[1].xyz, c2 = wp - unity_ShadowSplitSpheres[2].xyz, c3 = wp - unity_ShadowSplitSpheres[3].xyz;
                float4 d2 = float4(dot(c0, c0), dot(c1, c1), dot(c2, c2), dot(c3, c3));
                float4 w = d2 < unity_ShadowSplitSqRadii; w.yzw = saturate(w.yzw - w.xyz);
                if (dot(w, 1) < 0.5) return 1;
                float4 p = float4(wp, 1);
                float3 sc = mul(unity_WorldToShadow[0], p).xyz * w.x + mul(unity_WorldToShadow[1], p).xyz * w.y + mul(unity_WorldToShadow[2], p).xyz * w.z + mul(unity_WorldToShadow[3], p).xyz * w.w;
                return UNITY_SAMPLE_SHADOW(_SunCascade, sc);
            }
            // 附近燈火照亮霧氣：x 暖色, y 冷色
            float2 LampAt(float3 wp)
            {
                float2 gp = (wp.xz - _LampOrg.xy) * _LampOrg.z; if (any(gp <= 0) || any(gp >= _LampOrg.w)) return 0; int2 ce = int2(floor(gp)); float2 s = 0;
                [loop] for (int i = 0; i < 6; i++)
                {
                    int id = (int)(_LampIdx.Load(int3(ce.x * 3 + (i >> 2), ce.y, 0))[i & 3] * 65535 + 0.5); if (id == 0) break;
                    float4 lp = _LampDat.Load(int3(id, 0, 0)); float3 dl = lp.xyz - wp; float q = saturate(1 - dot(dl, dl) / max(lp.w * lp.w, 0.01)); if (q <= 0) continue;
                    float3 c = _LampDat.Load(int3(id, 1, 0)).rgb; q = q * q * q / (0.6 + dot(dl, dl) * 0.12); s += (c.r > c.b ? float2(c.r, 0) : float2(0, c.b)) * q;
                }
                return s;
            }
            float4 frag(v2f i) : SV_Target
            {
                float d = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(i.uv, 0, 0)));
                float2 q = i.uv * 2 - 1;
                float3 ray = _VFwd.xyz + _VRight.xyz * q.x + _VUp.xyz * q.y;
                float end = min(d, _VDist);
                const int N = 22; float s = 0, prev = 0, mist = 0; float2 lamp = 0; float j = Bayer(i.uv * _VRes.xy);
                for (int k = 0; k < N; k++)
                {
                    float t = (k + j) / N; float z = end * t * t; float dz = z - prev; prev = z;
                    float3 wp = _VCamPos.xyz + ray * z;
                    float dens = exp(-max(0, wp.y - _VCamPos.w) * 0.018) * (0.6 + 0.8 * VNoise(wp.xz * 0.07 + wp.y * 0.09 + _PixTime * 0.12));
                    s += SunAt(wp) * dens * dz;
                    float g = tex2Dlod(_GroundH, float4((wp.xz + _MistP.y) * _MistP.z, 0, 0)).r; float hh = wp.y - g;
                    float wisp = VNoise(wp.xz * 0.045 + _PixTime * float2(0.10, 0.06)) * 0.65 + VNoise(wp.xz * 0.13 - _PixTime * 0.09 + wp.y * 0.3) * 0.35;
                    float md = _MistP.x * exp(-max(0, hh - 0.6) / 3.4) * (0.25 + 1.5 * smoothstep(0.35, 0.75, wisp)); mist += md * dz;
                    if (z < 120) lamp += LampAt(wp) * (0.30 + md * 2.5) * dz;
                }
                return float4(s / _VDist, mist * 0.0125, lamp * 0.036);
            }
            ENDCG
        }
    }
}
