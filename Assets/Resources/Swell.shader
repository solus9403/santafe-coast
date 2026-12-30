Shader "Coast/Swell" {
Properties {
 _Reflection("Reflected coast",2D)="gray"{}
 _Ripple("Ripple normal",2D)="bump"{}
}
SubShader {Tags {"RenderType"="Opaque" "Queue"="Geometry+40"}
Pass {
Tags {"LightMode"="ForwardBase"}
CGPROGRAM
#pragma target 3.0
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_fog
#include "UnityCG.cginc"
#include "CoastLight.cginc"
#include "Lighting.cginc"
#include "CoastNoise.cginc"
sampler2D _Reflection,_Ripple;
float4x4 _MirrorVP;
struct v2f{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float4 mirror:TEXCOORD1;UNITY_FOG_COORDS(2)};
v2f vert(appdata_base v){
 v2f o;float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
 o.mirror=mul(_MirrorVP,float4(p,1));
 p.y+=.092*(coastNoise(p.xz*.052+_Time.y*.12)-.5);
 o.world=p;o.pos=UnityWorldToClipPos(p);UNITY_TRANSFER_FOG(o,o.pos);return o;
}
float4 frag(v2f i):SV_Target{
 float2 p=i.world.xz;float t=_Time.y;
 float2 a=UnpackNormal(tex2D(_Ripple,p*float2(.044,.125)+t*float2(.009,.018))).xy;
 float2 b=UnpackNormal(tex2D(_Ripple,p.yx*.09-t*float2(.012,.006))).yx;
 float fade=1-smoothstep(18,135,length(i.world.xz-_WorldSpaceCameraPos.xz));
 float2 swell=float2(coastNoise(p*float2(.23,.83)+t*.19),coastNoise(p.yx*float2(.45,.12)-t*.13))-.5;
 float2 slope=((a+b)*.24+swell*.17)*fade;
 float3 n=normalize(float3(slope.x,1,slope.y));
 float3 v=normalize(_WorldSpaceCameraPos-i.world);
 float fresnel=.13+.66*pow(1-saturate(dot(n,v)),5);
 float2 uv=i.mirror.xy/max(.001,i.mirror.w)*.5+.5;
 float2 edge=saturate(min(uv,1-uv)*12);
 float3 reflected=tex2D(_Reflection,clamp(uv+slope*.165,.002,.998)).rgb;
 float3 sky=lerp(float3(.51,.66,.75),reflected,edge.x*edge.y*step(.01,i.mirror.w));
 float2 coast=p-float2(310,0);
 float angle=atan2(coast.y,-coast.x);
 float distanceToShore=length(coast)-355+24*cos(3*angle)+12*cos(5*angle);
 float foam=(1-smoothstep(.2,7,distanceToShore))*smoothstep(.39,.72,coastNoise(p*.85+t*.16)+slope.x);
 float3 water=lerp(float3(.08,.39,.43),float3(.025,.18,.25),smoothstep(0,75,distanceToShore))*(1+.7*slope.y);
 float sun=pow(saturate(dot(reflect(-v,n),normalize(_WorldSpaceLightPos0.xyz))),180);
 float3 col=lerp(water,sky,fresnel)+_LightColor0.rgb*sun*.8;
 col=lerp(col,float3(.76,.86,.86),foam*.65);
 UNITY_APPLY_FOG(i.fogCoord,col);return float4(CoastGrade(col+CoastScatter(i.world-_WorldSpaceCameraPos)),1);
}
ENDCG
}
}
}
