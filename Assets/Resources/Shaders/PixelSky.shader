Shader "Medieval/PixelSky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0
            #include "PixelCommon.cginc"
            float4 _SkyTop, _SkyMid, _CloudCol, _CloudDark;
            float4 _SunPosDir; // 太陽真正方向 (w: 可見度)
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert(float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.d = v.xyz; return o; }
            float Fbm(float2 p) { return VNoise(p) * 0.5 + VNoise(p * 2.03 + 3.1) * 0.27 + VNoise(p * 4.1 + 9.7) * 0.15 + VNoise(p * 8.3 + 1.7) * 0.08; }
            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.d);
                float by = Bayer(i.pos.xy);
                float h = saturate(d.y);
                float g = floor(pow(h, 0.55) * 14 + by) / 14;
                float3 hor = lerp(_PixFogCol.rgb, _PixFogSun.rgb, pow(saturate(dot(d, _SunDirW.xyz)), 5));
                float3 c = g < 0.45 ? lerp(hor, _SkyMid.rgb, g / 0.45) : lerp(_SkyMid.rgb, _SkyTop.rgb, (g - 0.45) / 0.55);
                // 星空
                if (_PixNight > 0.02 && d.y > 0)
                {
                    float2 sp = d.xz / (d.y + 0.35) * 95;
                    float2 id = floor(sp);
                    float s = Hash21(id);
                    float2 fr = frac(sp) - 0.5;
                    if (s > 0.988 && max(abs(fr.x), abs(fr.y)) < 0.2 + 0.25 * frac(s * 91))
                        c += _PixNight * saturate(d.y * 4) * (0.55 + 0.45 * sin(_PixTime * 2 + s * 400)) * float3(0.9, 0.95, 1);
                }
                // 太陽與月亮
                float3 sd = _SunPosDir.xyz;
                float3 sr = normalize(cross(float3(0, 1, 0.01), sd)), su = cross(sd, sr);
                float2 sq = float2(dot(d, sr), dot(d, su));
                float front = step(0, dot(d, sd));
                float r = length(floor(sq * 150) / 150);
                c = lerp(c, float3(5.0, 4.2, 2.6), front * step(r, 0.045) * step(-0.08, sd.y));
                c += _PixFogSun.rgb * front * floor(saturate(1 - r / 0.22) * 5 + by) / 5 * 0.28 * saturate(sd.y * 5 + 0.6);
                sq = -sq; float back = 1 - front;
                float2 mq = floor(float2(dot(d, sr), dot(d, su)) * 170) / 170;
                float mr = length(mq), mr2 = length(mq - float2(0.017, 0.010));
                c = lerp(c, float3(0.93, 0.95, 1), back * step(mr, 0.038) * (0.35 + 0.65 * step(0.032, mr2)) * _PixNight);
                // 地平線外層層疊疊的山影
                {
                    float2 az = normalize(d.xz + 1e-5); float4 hz = float4(hor * float3(0.86, 0.91, 0.99), 1);
                    for (int m = 0; m < 3; m++)
                    {
                        float fq = 5.5 + m * 4.5, sd0 = m * 17.3 + 4; float rg = 1 - abs(VNoise(az * fq + sd0) * 2 - 1); float hh = (0.030 + 0.014 * (2 - m)) * (0.25 + rg * rg * 1.15) + 0.009 * VNoise(az * fq * 5.3 + sd0) + 0.0035 * VNoise(az * fq * 19 + sd0); hh = hh - 0.008 * m;
                        if (d.y < hh && d.y > -0.03) { float k = 0.30 + 0.22 * m; float3 mc = hor * lerp(float3(1, 1, 1), float3(0.60, 0.72, 0.88), k); float sn = step(0.020 + 0.010 * VNoise(az * fq * 9), d.y) * (m == 0 ? 0.40 : 0.18); mc = lerp(mc, hor * 1.16, sn * step(0.5, VNoise(float2(dot(az, float2(37, 61)) * fq, d.y * 90)))); c = lerp(mc, hor, saturate(1 - d.y / 0.016) * 0.75); }
                    }
                }
                // 雲
                if (d.y > 0.055)
                {
                    float2 sky=d.xz/(d.y+.12)*1.5;
                    float2 high=sky*1.54-_CloudWind.xy/1370+13.6;
                    float curl=VNoise(high*1.72)-.5;
                    float wisps=VNoise(high+curl*.44)*.72+.28*VNoise(high*3.36+curl);
                    // Only translucent high cirrus on the sky dome. All cumulus
                    // formations use the same world-space volume pass.
                    float thin=smoothstep(.47,.83,wisps)*smoothstep(.055,.21,d.y);
                    c=lerp(c,_CloudCol.rgb,thin*(.25+.21*_Overcast));
                }
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
