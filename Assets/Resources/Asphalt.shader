Shader "Coast/Asphalt" {
Properties {
_MainTex("Aggregate",2D)="white"{}
_BumpMap("Stone",2D)="bump"{}
}
SubShader {
Tags {"RenderType"="Opaque"}
CGPROGRAM
#pragma surface surf Standard fullforwardshadows finalcolor:finishCoast noforwardadd
#pragma target 3.0
#include "CoastNoise.cginc"
sampler2D _MainTex,_BumpMap;
float4x4 _Vehicle;
float4 _ShadowOffset;
float footprint(float2 p,float2 extent,float softness){
 float2 q=abs(p)-extent+.19;
 float d=length(max(q,0))+min(0,max(q.x,q.y))-.19;
 return 1-smoothstep(-softness,softness,d);
}
struct Input { float2 uv_MainTex; float3 worldPos; };
#include "CoastLight.cginc"
void finishCoast(Input i, SurfaceOutputStandard o,inout fixed4 col){
 col.rgb=CoastGrade(col.rgb+CoastScatter(i.worldPos-_WorldSpaceCameraPos));
}
void surf(Input i,inout SurfaceOutputStandard o){
 float2 uv=i.uv_MainTex;
 float3 base=tex2D(_MainTex,uv).rgb;
 float3 fine=tex2D(_MainTex,uv*3.0+.27).rgb;
 float macro=.65*coastNoise(i.worldPos.xz*.22)+.35*coastNoise(i.worldPos.xz*1.88);
 float patch=smoothstep(.34,.75,macro);
 float lane=abs(frac((uv.x*4.33333-1.5)/5)*5-2.5);
 float track=1-smoothstep(.04,.47,abs(lane-.8));
 float2 local=mul(_Vehicle,float4(i.worldPos,1)).xz;
 float2 p=abs(local);
 // Project the lower body, belt line and roof with a widening penumbra.
 float2 dir=_ShadowOffset.xz;
 float body=footprint(local-.46*dir,float2(.92,2.39),.06);
 float belt=footprint(local-1.07*dir,float2(.91,2.30),.11);
 float roof=footprint(local-1.72*dir+float2(0,.49),float2(.76,1.67),.18);
 float penumbra=max(max(body,belt),roof);
 float under=(1-smoothstep(.52,1.24,p.x))*(1-smoothstep(1.73,2.72,p.y));
 float contact=1-smoothstep(.02,.37,length((p-float2(.799,1.426))*float2(1.3,1)));
 float shade=(1-.32*under)*(1-.65*contact)*(1-.09*penumbra);
 float2 ahead=mul(_Vehicle,float4(i.worldPos,1)).xz;
 float lamp=(1-_Day)*smoothstep(1.9,4,ahead.y)*(1-smoothstep(12,38,ahead.y));
 lamp*=1-smoothstep(.45,1.1,abs(abs(ahead.x)-.76)/max(.1,ahead.y*.19));
 o.Emission=base*lamp*half3(.76,.81,.88);
 o.Albedo=(base*.68+fine*.32)*float3(.65,.67,.69)*(.85+.27*macro-.056*track)*shade;
 o.Occlusion=(1-.5*under)*lerp(.8,1,saturate(fine.g*2));
 float3 n=UnpackNormal(tex2D(_BumpMap,uv)),f=UnpackNormal(tex2D(_BumpMap,uv*3+.27));
 o.Normal=normalize(float3(n.xy*.32+f.xy*.23,1));
 o.Smoothness=.14+.095*track+.14*patch+.07*(1-fine.g);
}
ENDCG
}
Fallback "Standard"
}
