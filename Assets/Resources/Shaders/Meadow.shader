Shader "Medieval/Meadow" {
    Properties { _Reach ("Reach",Float)=82 }
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+6" }
        Cull Off
        Pass {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            #include "PixelCommon.cginc"
            float _Reach; sampler2D _MeadowCover;
            struct Input {float4 vertex:POSITION; float4 uv:TEXCOORD0; float2 root:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Output {float4 pos:SV_POSITION; half3 lit:COLOR0;half3 sky:COLOR1; float3 wp:TEXCOORD0;};
            Output vert(Input v){
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;UNITY_INITIALIZE_OUTPUT(Output,o);
                float4x4 M=GetObjectToWorldMatrix();
                float2 origin=float2(M._m03,M._m23);
                float2x2 basis=float2x2(M._m00,M._m02,M._m20,M._m22);
                float2 local=mul(basis,v.root);
                float2 xy=(local+1)*.5;
                float ground=M._m13+xy.x*M._m10+xy.y*M._m12+min(xy.x,xy.y)*M._m01;
                float cover=tex2Dlod(_MeadowCover,float4(((origin+local+3072)*.25+.5)/1537,0,0)).r;
                cover=smoothstep(.20,.91,cover)*M._m21;
                float3 p=float3(origin.x+local.x,ground,origin.y+local.y);
                float3 view=_WorldSpaceCameraPos.xyz-p;
                float d=length(view);
                float t=v.uv.y, rank=v.uv.z, seed=v.uv.w;
                float a=smoothstep(4+seed*2,11.4,d);
                float b=smoothstep(13+seed*4,31,d);
                // Sward.cs keeps the first 90/384 blades, then the first 20/384.
                float retained=rank>90.0/384.0?1-a:rank>20.0/384.0?1-b:1;
                float end=1-smoothstep(.57*_Reach,_Reach,d);
                // Anchor sparse patches to the root, independent of wind, camera and LOD.
                float habitat=VNoise(p.xz*.76);
                float threshold=frac(seed*13.61)*.85;
                float survive=smoothstep(threshold,threshold+.16,habitat);
                float grow=end*retained*cover*survive;
                float2 wind=WindField(p.xz);
                float flutter=sin(_PixTime*3.27+seed*25+p.x*.97+p.z*.79);
                float drift=wind.x+.14*flutter;
                float shape=.76+.23*sin(dot(p.xz,float2(.37,.62)))+.045*wind.y;
                p.xz+=mul(basis,v.vertex.xz-v.root)*grow;
                p.y+=v.vertex.y*shape*grow-.009;
                p.y-=.021*t*t*grow*drift*drift;
                p.xz+=t*t*grow*float2(.068*drift,.029*drift+.022*wind.y);
                float2 right=float2(view.z,-view.x)*rsqrt(max(.0001,dot(view.xz,view.xz)));
                float widen=1+.93*a+1.93*b;
                p.xz+=right*v.uv.x*widen*grow*(.72+.30*seed);
                float weather=saturate(.68*seed+.34*habitat+.12*wind.y);
                float3 low=float3(.137,.105,.076);
                float3 high=lerp(float3(.378,.275,.156),float3(.572,.49,.336),weather);
                float3 albedo=lerp(low,high,saturate(.11+t*1.07));
                albedo=lerp(albedo,float3(.331,.27,.182)*(1+.061*wind.y),smoothstep(13,72,d)*.79);
                float facing=saturate(dot(-view/max(.01,d),_SunDirW.xyz));
                float transmission=.29*t*facing*facing+.103*t*drift;
                float lightY=saturate(_SunDirW.y*.74+.18+transmission);
                o.sky=albedo*lerp(_AmbGround.rgb,_AmbSky.rgb,.48+.45*t);
                o.lit=albedo*_SunColor.rgb*lightY*(.80+.085*wind.y)*(1-_Overcast*.56);
                o.wp=p; o.pos=UnityWorldToClipPos(p);
                return o;
            }
            half4 frag(Output i):SV_Target{
                half shade=PixShadow(i.wp);
                return half4(i.sky+shade*i.lit,1);
            }
            ENDHLSL
        }
    }
}
