Shader "Coast/Asphalt" {
Properties {
_MainTex("Aggregate",2D)="white"{}
_BumpMap("Stone",2D)="bump"{}
}
SubShader {
Tags {"RenderType"="Opaque" "Queue"="Geometry+48"}
CGPROGRAM
#pragma surface surf Standard fullforwardshadows finalcolor:finishCoast noforwardadd
#pragma target 3.0
#include "CoastNoise.cginc"
sampler2D _MainTex,_BumpMap,_SongdoMap;
float4x4 _Vehicle,_Parked,_ParkedB,_ParkedC;
float _City;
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
 if(_City>.5 && abs(i.worldPos.x-224)<4.5 && i.worldPos.z> -62 && i.worldPos.z< -32)discard;
 float2 uv=i.uv_MainTex;
 float3 base=tex2D(_MainTex,uv).rgb;
 float3 fine=tex2D(_MainTex,uv*3.0+.27).rgb;
 float macro=_Day<=0?.5+.35*(fine.g-base.g):.65*coastNoise(i.worldPos.xz*.22)+.35*coastNoise(i.worldPos.xz*1.88);
 float patch=smoothstep(.34,.75,macro);
 float lane=abs(frac((uv.x*4.33333-1.5)/5)*5-2.5);
 float track=1-smoothstep(.04,.47,abs(lane-.8));
 float2 local=mul(_Vehicle,float4(i.worldPos,1)).xz;
 float2 p=abs(local);
 // Project the lower body, belt line and roof with a widening penumbra.
 float penumbra=0;
 if(_Day>0){
 float2 dir=_ShadowOffset.xz;
 float body=footprint(local-.46*dir,float2(.92,2.39),.06);
 float belt=footprint(local-1.07*dir,float2(.91,2.30),.11);
 float roof=footprint(local-1.72*dir+float2(0,.49),float2(.76,1.67),.18);
 penumbra=max(max(body,belt),roof);
 }
 float under=(1-smoothstep(.52,1.24,p.x))*(1-smoothstep(1.73,2.72,p.y));
 float contact=1-smoothstep(.02,.37,length((p-float2(.799,1.426))*float2(1.3,1)));
 float shade=(1-.32*under)*(1-.65*contact)*(1-.09*penumbra);
 // Two overlapping cutoffs, with a longer throw on the passenger side.
 float reach=35+6*smoothstep(-2,2,local.x)+36*_HighBeam;
 float beam=smoothstep(2.1,4.3,local.y)*(1-smoothstep(reach*.43,reach,local.y));
 float2 cone=abs(local.x+float2(.71,-.71))/max(.2,.43+local.y*(.24-.08*_HighBeam));
 float2 lobes=1-smoothstep(.18,1.24,cone);
 float strength=beam*(lobes.x+lobes.y)*(.55+.16*_HighBeam);
 float2 pool=float2(uv.x*4.33333-9.77,(frac(uv.y*.15)-.5)*28.53);
 float street=exp2(-dot(pool,pool*float2(.028,.016)));
 if(_City>.5)street=tex2D(_SongdoMap,(i.worldPos.xz+float2(1600,3000))/float2(2560,4800)).g;
 float back=smoothstep(2.28,2.9,-local.y)*(1-smoothstep(3,6,-local.y))*(1-smoothstep(.5,1.8,abs(p.x-.71)));
 o.Emission=base*(_Darkness*(strength*half3(.76,.89,1)+street*half3(.87,.63,.36))
   +back*(half3(.52,.01,.005)*(.18*_Darkness+.78*_Braking)+_Reverse*half3(.46,.53,.61)));
 o.Albedo=(base*.68+fine*.32)*float3(.65,.67,.69)*(.85+.27*macro-.056*track)*shade;
 // Each parked pose includes the car's footprint scale, even after a swap.
 float4 parkPos=float4(i.worldPos,1);
 float parked=footprint(mul(_Parked,parkPos).xz,float2(.94,2.37),.31);
 parked=max(parked,footprint(mul(_ParkedB,parkPos).xz,float2(.94,2.37),.31));
 parked=max(parked,footprint(mul(_ParkedC,parkPos).xz,float2(.94,2.37),.31));
 o.Albedo*=1-.68*parked;
 o.Occlusion=(1-.5*under)*lerp(.8,1,saturate(fine.g*2));
 float3 n=UnpackNormal(tex2D(_BumpMap,uv)),f=UnpackNormal(tex2D(_BumpMap,uv*3+.27));
 o.Normal=normalize(float3(n.xy*.32+f.xy*.23,1));
 o.Smoothness=.14+.095*track+.14*patch+.07*(1-fine.g);
}
ENDCG
}
Fallback "Standard"
}
