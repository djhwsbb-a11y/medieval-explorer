Shader "Medieval/PixelLit"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _FadeEnd ("Fade End", Float) = 0
        _Vary ("Tint Vary", Float) = 0
        _Near ("View Model Scale", Float) = 1
        _Flash ("Hit Flash", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    CGINCLUDE
    #include "PixelCommon.cginc"
    Texture2D _KingOil, _CourtOil, _ForgeTex;
    float4 _Color;
    float3 _HairLag;float4 _HairFit;float4x4 _HairSpace;
    float _GateTop; float _FadeEnd, _Vary, _Near, _Flash, _Cull; float4 _SkinC, _HairC; float4 _GlO, _GlD, _GlS; // 流光：握點、刀身方向（w＝1/長度）、位置／前緣寬／尾長／強度

    struct appdata
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
        float4 uv : TEXCOORD0;
        float4 color : COLOR;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    float BumpSign()
    {
        #if UNITY_UV_STARTS_AT_TOP
        return _ProjectionParams.x < 0 ? 1 : 1;
        #else
        return 1;
        #endif
    }
    float3 ObjPos() { return float3(unity_ObjectToWorld[0].w, unity_ObjectToWorld[1].w, unity_ObjectToWorld[2].w); }

    float3 WorldVert(appdata v)
    {
        float4 lp = v.vertex;
        if(v.uv.w == -2) {
            float flex=smoothstep(0,.385,.12-lp.y);
            float split=clamp(lp.x*4,-.65,.65);
            // Counter-rotate the lower locks towards the shoulder frame.
            if(_HairFit.w>0 && lp.y<.147) {
                float3 lower=lp.xyz;
                float k=smoothstep(0,.253,.147-lp.y);
                float front=smoothstep(-.020,.079,lp.z);
                float collar=_HairFit.w;
                float back=min(lower.z,clamp(_HairFit.z,-.055,0.)-collar+lp.z*.31);
                float chest=max(lower.z,.10+collar*.27+lp.z*.52);
                lower.z=lp.z+clamp(lerp(back,chest,front)-lp.z,-.138,.095);
                lower.x+=clamp(_HairFit.x,-.03,.03);
                lp.xyz=lerp(lp.xyz,mul((float3x3)_HairSpace,lower),k);
            }
            lp.xyz+=flex*float3(_HairLag.x,_HairLag.y+abs(_HairLag.x)*.09,_HairLag.z+split*_HairLag.x*.40);
        }
        float3 o = ObjPos();
        if (_FadeEnd > 0)
        {
            float d = distance(o.xz, _WorldSpaceCameraPos.xz);
            lp.xyz *= saturate((_FadeEnd - d) / (_FadeEnd * 0.25));
        }
        float3 wp = mul(unity_ObjectToWorld, float4(lp.xyz, 1)).xyz;
        float s = v.color.a;
        if (s > 0.001)
        {
            float ph = _PixTime * 1.7 + wp.x * 0.13 + wp.z * 0.17;
            float gust = 0.6 + 0.8 * VNoise(wp.xz / 24 + _PixTime * 0.5);
            wp.x += sin(ph) * s * 0.45 * gust;
            wp.z += cos(ph * 0.8 + 1.3) * s * 0.3 * gust;
        }
        if (_GateTop > 0) wp.y=min(wp.y,_GateTop);
        return wp;
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="Geometry" }
        Cull [_Cull]
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
            #include "AutoLight.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 wp : TEXCOORD1;
                float3 n : TEXCOORD2;
                float4 col : COLOR0;
                SHADOW_COORDS(3)
            };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_SETUP_INSTANCE_ID(v);
                o.wp = WorldVert(v);
                o.pos = UnityWorldToClipPos(lerp(_WorldSpaceCameraPos, o.wp, _Near)); // 第一人稱的手與武器往鏡頭縮，畫面不變但不會穿進場景
                o.uv = v.uv;
                o.n = SafeN(mul((float3x3)unity_ObjectToWorld, v.normal), float3(0,1,0));
                o.col = float4(v.color.rgb * _Color.rgb, 1);
                if (_Vary > 0)
                {
                    float3 p = ObjPos();
                    float h = Hash21(floor(p.xz * 3.1)), h2 = Hash21(floor(p.zx * 2.3) + 7);
                    if (v.uv.z > 15.5 && v.uv.z < 17.5) o.col.rgb *= 1 + _Vary * ((h2 - 0.5) * 0.30 + float3((h - 0.5) * 0.22, 0, (h - 0.5) * -0.16));
                }
                TRANSFER_SHADOW(o);
                return o;
            }
            float4 frag(v2f i, float facing : VFACE) : SV_Target
            {
                float kind = i.uv.w < -0.5 ? floor(0.5 - i.uv.w) : 0; float lay = floor(i.uv.z + 0.5); float4 t, mt; float2 gx = ddx(i.uv.xy), gy = ddy(i.uv.xy);
                bool structure = kind==9 || (lay>=8 && lay<=15) || lay==19;
                if (kind==9) kind=0;
                [branch] if (lay > 99.5) { t = _ModTex.SampleGrad(sampler_ModTex, float3(i.uv.xy, lay - 100), float3(gx, 0), float3(gy, 0)); if(kind==6)t.a=step(.355,t.a);else if(kind==5)t.a=step(.222,t.a);else if (kind == 2) t.a = t.a > .48 ? 1 : 0; else t.a = 1; mt = _ModMat.SampleGrad(sampler_ModMat, float3(i.uv.xy, lay - 100), float3(gx, 0), float3(gy, 0)); }
                else { t = _PixTex.SampleGrad(sampler_PixTex, float3(i.uv.xy, lay), float3(gx, 0), float3(gy, 0)); mt = _PixMat.SampleGrad(sampler_PixMat, float3(i.uv.xy, lay), float3(gx, 0), float3(gy, 0)); }
                [branch] if(kind==7 || kind==8){
                    t.rgb=kind==7?_KingOil.SampleGrad(sampler_ModTex,i.uv.xy,gx,gy).rgb:_CourtOil.SampleGrad(sampler_ModTex,i.uv.xy,gx,gy).rgb;
                    t.a=1; mt=float4(.5,.5,.18,0);
                }
                clip(t.a - 0.5);
                float fleck=0; Surf s; s.matte = 0; s.alb = kind == 1 && lay > 99.5 ? t.rgb * _SkinC.rgb * 1.22 : kind == 2 ? t.rgb * _HairC.rgb * 1.92 : t.rgb * i.col.rgb; if (kind == 1) _skinK = 1; s.gloss = mt.b; s.metal = lay==8 ? 0 : mt.a; // Cobble alpha stores height
                if(kind==4){
                    float relief=dot(t.rgb,float3(.299,.587,.114));
                    s.alb=i.col.rgb*(.42+.52*relief);
                    s.gloss=.43+.18*mt.b; s.metal=.72;
                }
                s.thin = (lay == 16 || lay == 17 || (lay >= 25 && lay <= 28) || lay == 30 || lay == 34 || lay == 35) ? 1 : 0;
                float3 n = SafeN(i.n, float3(0,1,0)); if (_Cull < 0.5 && facing < 0) n = -n; if (kind == 1) s.gloss = lay > 99.5 ? s.gloss : 0.36; if (kind == 3) s.gloss = 0.90; if (kind == 2) s.gloss = 0.42;
                // 由畫面導數建立切線空間，不需額外頂點資料
                float3 d1 = ddx(i.wp), d2 = ddy(i.wp); float2 u1 = ddx(i.uv.xy), u2 = ddy(i.uv.xy);
                float3 p2 = cross(d2, n), p1 = cross(n, d1);
                float3 T = p2 * u1.x + p1 * u2.x, B = p2 * u1.y + p1 * u2.y;
                float inv = 1 / sqrt(max(max(dot(T, T), dot(B, B)), 1e-12));
                float2 nm = (mt.rg * 2 - 1.0) * (_FadeEnd > 0 ? 0 : 1);
                s.n = SafeN(n * sqrt(saturate(1 - dot(nm, nm))) + (T * nm.x + B * nm.y) * inv * BumpSign(), n);
                bool fab = lay == 20 || lay == 37 || lay == 38; bool soft = fab || lay == 22 || lay == 23 || lay == 24 || lay == 30 || lay == 33 || lay == 32 || lay == 16 || lay == 17 || lay == 34 || lay == 35; s.matte = (fab || lay == 22 || lay == 23 || lay == 30) ? 1 : 0; s.fuzz = fab ? 0.30 : lay == 23 ? 0.22 : 0; s.hide = lay == 33 ? 1 : 0;
                if(kind==6){
                    s.thin=.76; s.gloss=.12; s.matte=.93;
                    s.alb=lerp(s.alb*1.20,float3(.39,.53,.18)*(.44+s.alb.g),saturate(2.8*(s.alb.g-s.alb.r)));
                    s.n=normalize(n+float3(0,.22,0));
                }
                if(kind==5) {
                    float y=dot(t.rgb,float3(.27,.60,.13));
                    fleck=saturate(.45+.29*sin(i.wp.x*.192+i.wp.z*.24)+.24*sin(i.wp.y*.37+i.wp.z*.074));
                    s.alb=lerp(float3(1.36,.70,.145),float3(1.64,1.15,.35),fleck)*(.18+.93*y)*1.22;
                    s.thin=.64;s.matte=.88;s.gloss=.16;
                    s.n=normalize(lerp(float3(0,1,0),n,.64));
                }
                if(s.hide>.5) {
                    s.gloss=clamp(.19+mt.b*.55+.12*(t.r-.45),.19,.48);
                    s.alb*=1.075;
                }
                if(lay==21||lay==39||kind==4)
                    s.gloss=clamp(.33+.62*s.gloss,.50,.84);
                // 一次帶 mip 的取樣同時提供細法線、研磨方向和局部粗糙度。
                // 鍛鋼、鎖環、鑲邊與匯入模型的金屬遮罩共用，保留底圖色澤。
                float3 toEye=_WorldSpaceCameraPos.xyz-i.wp;
                float range2=dot(toEye,toEye);
                float detail=_FinishStrength*(1-smoothstep(9,169,range2));
                [branch] if(detail>.001 && _FadeEnd<=0 && s.thin<.5 && i.uv.w<=0 &&
                    (kind==0 || kind==4) && lay!=18 && lay!=31)
                {
                    float metal=saturate(s.metal);
                    float freq=lay>=100 ? 11.0 : lay==32 ? 1.6 : 3.0;
                    float4 micro=_ForgeTex.SampleGrad(sampler_PixTex,i.uv.xy*freq,gx*freq,gy*freq);
                    float wear=micro.a;
                    float grain=micro.b-.5;
                    float etch=lay==39 ? 1 : 0;
                    float depth=lerp(.095,.224,metal)+.072*etch;
                    float2 mark=(micro.rg-.5)*depth;
                    s.n=SafeN(s.n+(T*mark.x+B*mark.y)*inv*detail,s.n);
                    float relief=grain*lerp(.095,.21,metal)-wear*metal*(.21+.10*etch);
                    s.alb*=1+detail*relief;
                    float change=(grain*.24-.21*wear-.062)*metal+.04*grain;
                    s.gloss=clamp(s.gloss+detail*change,.02,.94);
                }
                if(structure && i.uv.w<=0){
                    // 冷灰石材與燻木。世界座標上的斑駁跨過重複的牆面與屋瓦。
                    float luma=dot(s.alb,float3(.27,.62,.11));
                    float stain=VNoise(i.wp.xz*.41+i.wp.y*float2(.17,.63))-.5;
                    float crevice=saturate(dot(nm,nm)*2.4);
                    float weather=(.16*stain-.16*crevice)*_FinishStrength;
                    s.alb=lerp(luma.xxx,s.alb,.71)*float3(.94,.93,.91)*(1+weather);
                    s.gloss=saturate(s.gloss+weather*(1-s.metal));
                }
                if (_FadeEnd <= 0 && !soft && kind==0 && lay!=18 && s.thin<.5) ApplyWet(s, n, i.wp);
                if(lay==25||lay==26){
                    float grass=saturate(.38+3.2*(s.alb.g-s.alb.r));
                    s.alb=lerp(s.alb,float3(.29,.365,.19)*(.49+1.15*s.alb.g),grass);
                }
                float sh = SHADOW_ATTENUATION(i);
                float3 c = Shade(s, i.wp, sh, i.pos.xy, CloudShade(i.wp));
                if(kind==7 || kind==8) c+=s.alb*(.25-.14*_PixNight);
                // Close range facial fill, soft grazing highlights on hair and a small corneal glint.
                if (kind > 0.5)
                {
                    float3 viewDir = normalize(_WorldSpaceCameraPos.xyz-i.wp);
                    float rim=1-saturate(dot(viewDir,s.n));
                    float3 fill=_AmbSky.rgb;
                    if(kind==1) c+=fill*s.alb*(0.135+0.085*rim);
                    if(kind==2){
                        // Preserve the authored hair mesh and derive fine, filtered fibres only for close-ups.
                        if(_HairFit.w>0) {
                            float3 local=mul(unity_WorldToObject,float4(i.wp,1)).xyz;
                            float a=atan2(local.x,local.z+.012);
                            float root=smoothstep(.035,.22,local.y);
                            float flow=lerp(local.x+.33*local.z,.074*a,root);
                            flow+=.0017*sin(34*local.y+12*a)+.0008*sin(9*local.y+21*a);
                            float contrast=1-smoothstep(.0012,.0041,fwidth(flow));
                            float detail=.11*sin(flow*1330)+.085*sin(flow*2250+.75)+.075*sin(flow*697);
                            c*=1+contrast*detail*.32;
                            c+=float3(.030,.026,.024)*contrast*(.48+detail*.55)*saturate(1.2-rim);
                        }
                        float3 strand=B*rsqrt(max(dot(B,B),1e-16));
                        float3 h=normalize(viewDir+_SunDirW.xyz);
                        float shift=(mt.r-.5)*.35;
                        float u=dot(strand,h)+shift;
                        float comb=pow(saturate(1-u*u),28)+.38*pow(saturate(1-(u+.21)*(u+.21)),14);
                        float fiber=saturate(dot(t.rgb,float3(.30,.59,.11)));
                        float3 softLight=lerp(dot(fill,float3(.30,.59,.11)).xxx,fill,.40);
                        float3 tint=sqrt(saturate(s.alb))*float3(1.06,1,.94);
                        float luma=dot(c,float3(.30,.59,.11));
                        c=lerp(c,luma*float3(1.05,1,.96),saturate(.50-max(_HairC.r,_HairC.b))*.88);
                        c+=tint*(softLight*(.12+.29*rim*rim)+_SunColor.rgb*comb*sh*.18)*(.52+.86*fiber);
                    }
                    if(kind==3){
                        float3 gl=normalize(viewDir+float3(-.16,.22,0));
                        c+=fill*(.135+1.65*pow(saturate(dot(gl,s.n)),136));
                    }
                }
                float em = i.uv.w > 1.5 ? 1 : max(0, i.uv.w) * _PixNight;
                em *= t.a > 0.998 ? 1 : 0;
                if(kind==5) {
                    c+=s.alb*(.35+.22*_PixNight)*(.8+.22*fleck);
                }else if(i.uv.w>2.5){
                    float amber=smoothstep(.32,.88,t.r);
                    c+=float3(2.5,1.32,.32)*amber*(.58+.42*_PixNight);
                }else c = lerp(c, t.rgb * i.col.rgb * (i.uv.w > 1.5 ? 2.3 : 1.7), em);
                c = lerp(c, float3(1.9, 1.7, 1.45), _Flash * 0.75);
                if (_GlS.w > 0.001)
                {
                    float3 q = i.wp - _GlO.xyz; float a = dot(q, _GlD.xyz), r = length(q - _GlD.xyz * a) * _GlD.w; float x = _GlS.x - (a * _GlD.w + r * 1.7); // 中央領先、兩側略後，前端成流線形
                    float core = exp(-x * x / (_GlS.y * _GlS.y)), tail = x > 0 ? exp(-x / _GlS.z) * (1 - exp(-x / 0.03)) : 0; float bl = smoothstep(0.10, 0.17, a * _GlD.w) * saturate(s.metal * 1.6 - 0.2);
                    float3 eye=normalize(_WorldSpaceCameraPos-i.wp);
                    float3 rv=reflect(-eye,s.n);
                    float band=pow(saturate(1-abs(rv.y-.24)*1.5),4);
                    float3 glint=lerp(float3(.98,.80,.62),float3(.91,.97,1),saturate(.95-Inside(i.wp)));
                    float power=.18+.65*dot(_AmbSky.rgb,float3(.25,.65,.1))+.36*sh*(1-_Overcast)*(1-_PixNight);
                    c+=glint*power*(core*.69+tail*.31+band*.26)*bl*_GlS.w;
                }
                c = Finite(c, s.alb * _AmbSky.rgb);
                return float4(PixFogApply(c, i.wp), _FadeEnd > 0 ? 0 : 1);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
            struct v2f { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 wp = WorldVert(v);
                if (unity_LightShadowBias.z != 0.0)
                {
                    float3 n = normalize(mul((float3x3)unity_ObjectToWorld, v.normal));
                    float3 ld = normalize(UnityWorldSpaceLightDir(wp));
                    float ca = dot(n, ld);
                    wp -= n * (unity_LightShadowBias.z * sqrt(max(0, 1 - ca * ca)));
                }
                o.pos = UnityApplyLinearShadowBias(UnityWorldToClipPos(wp));
                o.uv = float3(v.uv.xy, floor(v.uv.z + 0.5));
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                if (i.uv.z < 99.5) clip(UNITY_SAMPLE_TEX2DARRAY_LOD(_PixTex, i.uv, 0).a - 0.5); else clip(_ModTex.SampleLevel(sampler_ModTex, float3(i.uv.xy, i.uv.z - 100), 1).a - 0.35);
                return 0;
            }
            ENDCG
        }
    }
}
