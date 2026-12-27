#ifndef PIXEL_COMMON
#define PIXEL_COMMON
// URP 版：原本 Built-in 的 UnityCG/AutoLight 換成 URP ShaderLibrary，
// 光照仍是自寫的（太陽/燈火全域變數），只有陰影改用 URP 主光陰影貼圖。
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/UnityInstancing.hlsl"

// ---- Built-in 相容層 ----
#define UNITY_DECLARE_TEX2DARRAY(name) Texture2DArray name; SamplerState sampler##name
#define UNITY_SAMPLE_TEX2DARRAY_LOD(tex, uv, lod) tex.SampleLevel(sampler##tex, uv, lod)
#define UNITY_DECLARE_DEPTH_TEXTURE(name)
#define UNITY_DECLARE_SHADOWMAP(name)
#define SAMPLE_DEPTH_TEXTURE(tex, uv) SampleSceneDepth(uv)
#define SAMPLE_DEPTH_TEXTURE_LOD(tex, uv) SampleSceneDepth((uv).xy)
#define SAMPLE_DEPTH_TEXTURE_PROJ(tex, coord) SampleSceneDepth((coord).xy / (coord).w)
#define UNITY_PROJ_COORD(x) (x)
#define UNITY_INITIALIZE_OUTPUT(type, o) o = (type)0
float LinearEyeDepth(float d) { return LinearEyeDepth(d, _ZBufferParams); }
float Linear01Depth(float d) { return Linear01Depth(d, _ZBufferParams); }
float4 UnityObjectToClipPos(float4 v) { return TransformObjectToHClip(v.xyz); }
float4 UnityWorldToClipPos(float3 wp) { return TransformWorldToHClip(wp); }
float3 UnityObjectToWorldNormal(float3 n) { return TransformObjectToWorldNormal(n); }
float3 UnityObjectToViewPos(float4 v) { return TransformWorldToView(TransformObjectToWorld(v.xyz)); }
float4 PixScreenPos(float4 pos)
{
    float4 o = pos * 0.5;
    o.xy = float2(o.x, o.y * _ProjectionParams.x) + o.w;
    o.zw = pos.zw;
    return o;
}
// URP 主光陰影（取代 AutoLight 的 SHADOW_ATTENUATION）
float PixShadow(float3 wp)
{
    return MainLightRealtimeShadow(TransformWorldToShadowCoord(wp));
}

UNITY_DECLARE_TEX2DARRAY(_PixTex);
UNITY_DECLARE_TEX2DARRAY(_ModTex); // 現成模型的貼圖頁，層號從 100 開始
UNITY_DECLARE_TEX2DARRAY(_ModMat);
float4 _SunDirW;    // xyz 方向
float4 _SunColor;
float4 _AmbSky;
float4 _AmbGround;
float4 _PixFogCol;
float4 _PixFogSun;
float4 _PixFog;     // x 密度, y 高度衰減, z 上限
float _PixNight;
float _PixTime;
float4 _CloudWind; // xz travel in metres, integrated weather time
float _Overcast;
// The same travelling gust drives near blades and the sheen across distant fields.
float2 WindField(float2 xz)
{
    float phase=dot(xz,float2(.64,.31))-_PixTime*1.78;
    float swell=sin(phase+.86*sin(dot(xz,float2(.16,-.29))-.55*_PixTime));
    float ripple=sin(dot(xz,float2(1.43,.51))-_PixTime*2.71);
    return float2(.38+swell*.46+.16*ripple,swell*.69+.31*ripple)*(1+.22*_Overcast);
}
Texture2D<float4> _LampIdx, _LampDat; // 每 8 公尺一格，最多 12 盞燈
float4 _LampOrg;

// Zero-length or invalid normals fall back to d instead of becoming NaN.
float3 SafeN(float3 v, float3 d) { float q = dot(v, v); return q > 1e-12 ? v * rsqrt(q) : d; }
// Bit test: the compiler may drop isnan(). One bad pixel would spread through the bloom blur as a 96 px square.
bool Good(float3 c) { return all((asuint(c) & 0x7fffffffu) < 0x7f800000u); }
float3 Finite(float3 c, float3 d) { return Good(c) ? clamp(c, 0, 64) : d; }

float Bayer(float2 p)
{
    static const float m[16] = { 0,8,2,10, 12,4,14,6, 3,11,1,9, 15,7,13,5 };
    int2 q = int2(fmod(abs(floor(p)), 4));
    return (m[q.y * 4 + q.x] + 0.5) / 16.0;
}

float Hash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float VNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x), lerp(Hash21(i + float2(0, 1)), Hash21(i + 1), f.x), f.y);
}

float CloudShade(float3 wp)
{
    float n = VNoise((wp.xz-_CloudWind.xy)/320) * 0.65 + VNoise((wp.xz-_CloudWind.xy*.68)/123) * 0.35;
    return lerp(0.30, 1.0, smoothstep(0.33 + _Overcast * 0.3, 0.50 + _Overcast * 0.3, n));
}

UNITY_DECLARE_TEX2DARRAY(_PixMat);
TextureCube _EnvCube; SamplerState sampler_EnvCube;
float _EnvOn, _WetGround, _FinishStrength;
float4 _Shelter;
float _Showers;
float Inside(float3 wp){
    float3 d=wp-_Shelter.xyz;
    return _Shelter.w*saturate(1-dot(d,d)*.0064);
}

struct Surf { float3 alb; float3 n; float gloss; float metal; float thin; float matte; float fuzz; float hide; };

float3 EnvColor(float3 r, float rough)
{
    float up = saturate(r.y * 1.4 + 0.25);
    float3 sky = lerp(_PixFogCol.rgb, _AmbSky.rgb * 1.25, saturate(r.y));
    float3 fall = lerp(_AmbGround.rgb * 0.8, sky, up);
    if (_EnvOn < 0.5) return fall;
    // 依粗糙度擴大反射範圍，濕石與玻璃保留清楚的輪廓。
    float mip = rough * (1.7 - .7 * rough) * 6;
    float3 e = _EnvCube.SampleLevel(sampler_EnvCube, r, mip).rgb;
    return lerp(e, fall, .05 + .16 * rough);
}

// 雨後地面濕潤與積水
void ApplyWetDetail(inout Surf s, float3 gn, float3 wp, float paving, float stoneHeight)
{
    if (_WetGround < 0.01) return;
    float up = saturate(gn.y * 2 - 1);
    float pud = smoothstep(0.50, 0.62, VNoise(wp.xz * 0.55) * 0.65 + VNoise(wp.xz * 1.9) * 0.35) * up * up;
    float wetness=_WetGround*(1-smoothstep(.15,.7,Inside(wp)));
    // Drain the stone crowns. Rain collects first in recesses between the pavers.
    // The mask is registered to the source height map and stable in world space.
    float basin=1-smoothstep(.12,.72,stoneHeight);
    float water=smoothstep(.47,.83,basin*.62+pud*.52+.11*wetness)*up*up;
    pud=lerp(pud,water,paving);
    float w = wetness * (0.20 + 0.80 * up) * lerp(1,.38+.62*basin,paving);
    s.alb *= 1 - 0.38 * w * (1 - s.metal);
    s.gloss = lerp(s.gloss, max(s.gloss, 0.62), w);
    float p = pud * saturate(wetness * 1.4 - 0.3) * (1-s.metal);
    float2 offset=wp.xz-_WorldSpaceCameraPos.xz;
    float close=saturate(1-dot(offset,offset)*.0018);
    [branch] if (p*close*_Showers>.01){
        float2 uv=wp.xz*1.62;
        float h=Hash21(floor(uv));
        float t=frac(h*9+_PixTime*1.95);
        float2 v=frac(uv)-.37-.26*float2(h,frac(h*17));
        float dx=length(v)-t*.37;
        float ring=dx*exp2(-dx*dx*750)*(1-t);
        gn.xz+=v*ring*(33*_Showers*close);
    }
    s.gloss = lerp(s.gloss, 0.96, p);
    s.n = normalize(lerp(s.n, gn, p));
}

void ApplyWet(inout Surf s, float3 gn, float3 wp) { ApplyWetDetail(s,gn,wp,0,0); }
static float _skinK = 0; // 皮膚：光線會稍微透進去，明暗交界帶一點紅
float3 Shade(Surf s, float3 wp, float shadow, float2 px, float cloud)
{
    float3 L = _SunDirW.xyz;
    float3 V = normalize(_WorldSpaceCameraPos - wp);
    float3 n = s.n;
    float ndv = saturate(dot(n, V)) + 1e-3;
    float sh = shadow * cloud;
    float by = Bayer(px) - 0.5;
    float ndl = saturate(dot(n, L));
    float l = lerp(ndl, saturate(ndl * 0.6 + 0.4), s.thin) * sh;
    l = saturate(l + by * .009);
    float3 F0 = lerp(0.04, s.alb, s.metal);
    float3 dif = s.alb * (1 - s.metal * 0.74);
    float3 amb = lerp(_AmbGround.rgb, _AmbSky.rgb, n.y * 0.5 + 0.5); amb = lerp(amb, dot(amb, float3(0.3, 0.59, 0.11)).xxx, 0.38 * s.matte * (1 - _PixNight * 0.6));
    float3 lt = l; if (_skinK > 0.5) { float nd = dot(n, L); float3 w = float3(0.38, 0.17, 0.11); lt = saturate((nd + w) / (1 + w)); lt = lt * lerp(lt, 1, 0.35) * sh; }
    // Diffuse skylight on skin in shadow, retaining sunlit and night contrast.
    if (_skinK > 0.5) amb += _AmbSky.rgb * float3(0.53,0.45,0.41) * (1 - saturate(lt.g * 1.5)) * (0.4 + 0.6 * ndv);
    float inside=Inside(wp);
    amb=lerp(amb,amb*float3(.94,.82,.73)+float3(.049,.032,.022),inside);
    // Low-frequency light returning from the ground on shaded walls and faces.
    float bounce = (1 - inside) * saturate(L.y * 3.0) * (1 - .78*l) * saturate(.68 - n.y*.46);
    amb += _AmbGround.rgb * _SunColor.rgb * float3(.58,.47,.37) * bounce;
    // 朝下與背光面保留天空、地面反彈光的色差，避免牆角泛白。
    float shelter = (1 - sh) * saturate(.55 - .45*n.y) * (1 - s.thin);
    amb *= 1 - .22 * shelter * _FinishStrength;
    float3 c = dif * (amb + _SunColor.rgb * lt);
    // 葉片與草透光
    float back = pow(saturate(dot(-V, L)), 3);
    c += s.alb * s.alb * _SunColor.rgb * (back * 0.95 + 0.14) * s.thin * lerp(sh,cloud,.16*back);
    // 陽光高光
    float variance=dot(ddx(n),ddx(n))+dot(ddy(n),ddy(n));
    float rough = max(1-s.gloss, .125+.085*s.metal+min(.18,variance*.12)); float a = rough * rough; float a2 = a * a;
    float3 H = SafeN(V + L, n); float nh = saturate(dot(n, H)); float d = nh * nh * (a2 - 1) + 1;
    float D = a2 / (3.14159 * d * d); float k = a * 0.5; float vis = 0.25 / ((ndv * (1 - k) + k) * (ndl * (1 - k) + k));
    float3 F = F0 + (1 - F0) * pow(1 - saturate(dot(V, H)), 5);
    float gl = 1 - s.matte;
    // 粗布與毛皮的絨毛：邊緣柔柔的一圈，不是反光
    c += s.alb * (s.fuzz * pow(saturate(1 - ndv), 2.5)) * (amb * 0.6 + _SunColor.rgb * sh * saturate(dot(n, L) * 0.6 + 0.4));
    // 皮革的油光：很寬、很淡
    c += s.hide * _SunColor.rgb * sh * ndl * (s.gloss * 0.35) * pow(max(nh, 1e-4), 13);
    c += s.hide * (.048+.12*(1-ndv)*(1-ndv)) * amb * (.55+.45*ndl);
    float sunSpec=D*vis;
    c += gl * (sunSpec/(1+.125*sunSpec)) * F * ndl * sh * _SunColor.rgb * 1.35;
    // 環境反射
    float fr = pow(saturate(1 - ndv), 5);
    float3 Fe = F0 + (max(s.gloss.xxx, F0) - F0) * fr;
    float3 r = reflect(-V, n);
    float refl = lerp(s.gloss * s.gloss, 1, s.metal) * (1 - 0.6 * s.hide);
    // 鍛鋼：反射帶霧面、去掉大半天空的藍，看起來是鋼而不是鏡子
    float3 ev = EnvColor(r, rough*(1-.23*s.metal)); ev = lerp(ev, dot(ev, float3(0.3, 0.59, 0.11)) * float3(1.01, 1.0, .985), saturate(.79 * s.metal - .24*inside*s.metal));
    float film=(1-s.metal)*smoothstep(.65,.94,s.gloss)*_WetGround*(1-inside)*saturate(n.y);
    float visibility = lerp(1, saturate(1 - .43*rough - .36*shelter), _FinishStrength);
    c += gl * ev * Fe * refl * visibility * (1+.13*s.metal+1.1*film);
    c += gl * s.metal * _AmbSky.rgb * (.028 + .085*fr) * (1-inside*.70);

    // 天空邊緣光
    c += _AmbSky.rgb * dif * pow(saturate(1 - ndv), 3) * (0.35 - 0.23 * s.matte) * saturate(n.y * 0.5 + 0.7);
    // 火把與燈
    float2 gp = (wp.xz - _LampOrg.xy) * _LampOrg.z; int2 ce = int2(floor(gp));
    if (all(gp > 0) && all(gp < _LampOrg.w))
    [loop] for (int i = 0; i < 12; i++)
    {
        int id = (int)(_LampIdx.Load(int3(ce.x * 3 + (i >> 2), ce.y, 0))[i & 3] * 65535 + 0.5); if (id == 0) break;
        float4 lp = _LampDat.Load(int3(id, 0, 0)); float3 dl = lp.xyz - wp;
        float q = saturate(1 - dot(dl, dl) / max(lp.w * lp.w, 0.01));
        if (q <= 0) continue;
        float3 ld = normalize(dl + 0.0001); float nl = saturate(dot(n, ld));
        float at = q*q*(.68+.32*q);
        float3 tc = _LampDat.Load(int3(id, 1, 0)).rgb * at;
        c += dif * tc * (0.125 + .93*nl + .11*inside);
        c += s.hide * tc * (.025+.073*nl)*s.gloss;
        float nh2 = saturate(dot(n, normalize(V + ld))); float d2 = nh2 * nh2 * (a2 - 1) + 1;
        float lampSpec=.07958*a2/(d2*d2);
        c += gl * (lampSpec/(1+.21*lampSpec)) * Fe * tc * nl * 1.24;
        c += gl * tc * (.095*s.metal+.066*film) * pow(nh2,26) * q;
    }
    return c;
}

float3 PixFogApply(float3 col, float3 wp)
{
    float3 v = wp - _WorldSpaceCameraPos;
    float dist = length(v);
    float3 dir = v / max(dist, 0.001);
    float hf = exp(-max(0, (wp.y + _WorldSpaceCameraPos.y) * 0.5) * _PixFog.y);
    float f = 1 - exp(-pow(dist * _PixFog.x, 1.5) * (0.35 + 0.65 * hf));
    float s = pow(saturate(dot(dir, _SunDirW.xyz)), 5);
    return lerp(col, lerp(_PixFogCol.rgb, _PixFogSun.rgb, s), lerp(min(f, _PixFog.z), 1, smoothstep(280,660,_WorldSpaceCameraPos.y)*smoothstep(1800,4000,dist)));
}
#endif
