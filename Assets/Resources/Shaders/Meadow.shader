Shader "Medieval/Meadow" {
    Properties { _Reach ("Reach",Float)=82 }
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+6" }
        Cull Off
        Pass {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_instancing
            #pragma instancing_options nolightprobe nolightmap
            #include "PixelCommon.cginc"
            #include "AutoLight.cginc"
            float _Reach; sampler2D _MeadowCover;
            struct Input {float4 vertex:POSITION; float4 uv:TEXCOORD0; float2 root:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Output {float4 pos:SV_POSITION; half3 lit:COLOR0;half3 sky:COLOR1;SHADOW_COORDS(0)};
            Output vert(Input v){
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;UNITY_INITIALIZE_OUTPUT(Output,o);
                float4x4 M=unity_ObjectToWorld;
                float2 origin=float2(M._m03,M._m23);
                float2 local=mul((float2x2)float2x2(M._m00,M._m02,M._m20,M._m22),v.root);
                float2 xy=(local+1)*.5;
                float ground=M._m13+xy.x*M._m10+xy.y*M._m12+min(xy.x,xy.y)*M._m01;
                float cover=tex2Dlod(_MeadowCover,float4(((origin+local+3072)*.25+.5)/1537,0,0)).r;
                cover=smoothstep(.20,.91,cover)*M._m21;
                float3 p=mul(M,float4(v.vertex.x,0,v.vertex.z,1));
                p.y=ground;
                float3 view=_WorldSpaceCameraPos.xyz-p;
                float d=length(view);
                float t=v.uv.y, rank=v.uv.z, seed=v.uv.w;
                float a=smoothstep(4+seed*2,11.4,d);
                float b=smoothstep(13+seed*4,31,d);
                float retained=rank>.234375?1-a:rank>.052084?1-b:1;
                float end=1-smoothstep(.57*_Reach,_Reach,d);
                float grow=end*retained*cover;
                float2 wind=WindField(p.xz);
                float flutter=sin(_PixTime*3.27+seed*25+p.x*.97+p.z*.79);
                float drift=wind.x+.14*flutter;
                float shape=.76+.23*sin(dot(p.xz,float2(.37,.62)))+.09*wind.y;
                
                p.y+=v.vertex.y*shape*grow-.009;
                p.y-=.033*t*t*drift*drift;
                p.xz+=t*t*grow*float2(.102*drift,.041*drift+.031*wind.y);
                float2 right=normalize(float2(view.z+.0001,-view.x));
                float widen=1+1.05*a+2.56*b;
                p.xz+=right*v.uv.x*widen*grow*(.59+.40*seed);
                float light=saturate(.44+.24*wind.y+.26*seed+.16*drift);
                float3 low=float3(.12,.17,.095), high=lerp(float3(.215,.313,.157),float3(.374,.403,.204),light);
                float3 albedo=lerp(low,high,saturate(.08+t*1.1))*(.93+.14*seed);
                albedo=lerp(albedo,float3(.288,.354,.195)*(1+.077*wind.y),smoothstep(13,72,d)*.84);
                float facing=saturate(dot(-view/max(.01,d),_SunDirW.xyz));
                float transmission=.29*t*facing*facing+.103*t*drift;
                float lightY=saturate(_SunDirW.y*.74+.18+transmission);
                o.sky=albedo*lerp(_AmbGround.rgb,_AmbSky.rgb,.48+.45*t);
                o.lit=albedo*_SunColor.rgb*lightY*(.80+.085*wind.y)*(1-_Overcast*.56);
                o.pos=UnityWorldToClipPos(p);
                TRANSFER_SHADOW(o);
                return o;
            }
            half4 frag(Output i):SV_Target{
                half shade=SHADOW_ATTENUATION(i);
                return half4(i.sky+shade*i.lit,1);
            }
            ENDCG
        }
    }
}
