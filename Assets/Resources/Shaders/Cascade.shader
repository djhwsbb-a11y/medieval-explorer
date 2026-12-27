Shader "Medieval/Cascade"
{
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Pass
  {
   Tags { "LightMode"="UniversalForward" }
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "PixelCommon.cginc"
   struct V {float4 pos:SV_POSITION;float3 wp:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float3 p:TEXCOORD3;};
   V vert(float4 v:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
    V o;o.p=v.xyz;o.uv=uv;
    v.xz+=n.xz*uv.x*.00075*sin(uv.y*63-_PixTime*10);
    o.n=UnityObjectToWorldNormal(n);o.wp=mul(GetObjectToWorldMatrix(),v).xyz;o.pos=UnityWorldToClipPos(o.wp);return o;
   }
   float4 frag(V i):SV_Target {
    float3 view=normalize(_WorldSpaceCameraPos-i.wp);
    float stream=i.uv.x;
    float2 pos=i.p.xz;
    float radius=i.p.y>.7?.125:.284;
    float angle=round(atan2(pos.x,pos.y)*1.27324)*.785398;
    float2 off=pos-radius*float2(sin(angle),cos(angle));
    float r=length(off);
    float wave=sin(r*415-_PixTime*8)*exp(-19*r);
    float swirl=sin(i.uv.y*97-_PixTime*29)*.5+.5;
    float3 n=normalize(i.n+float3(.047*sin(pos.x*160+_PixTime*2)+wave*.12,0,.048*cos(pos.y*145-_PixTime*1.8)+wave*.09));
    float f=pow(1-saturate(abs(dot(n,view))),3);
    float3 sun=_SunColor.rgb*pow(saturate(dot(reflect(-view,n),_SunDirW.xyz)),85);
    float light=.24+.76*saturate(_AmbSky.g*1.85+_SunColor.g*.42);
    float3 col=lerp(float3(.09,.29,.32),float3(.55,.76,.85),.23+f*.65+stream*.43)*light;
    col+=sun*.85+light*(.17*wave+exp(-r*102)*.45+stream*(.15+.21*swirl));
    return float4(PixFogApply(col,i.wp),.62+stream*.13+f*.18);
   }
   ENDHLSL
  }
 }
}
