Shader "Coast/Asphalt" {
Properties {
_MainTex("Aggregate",2D)="white"{}
_BumpMap("Stone",2D)="bump"{}
}
SubShader {
Tags {"RenderType"="Opaque"}
CGPROGRAM
#pragma surface surf Standard fullforwardshadows
#pragma target 3.0
sampler2D _MainTex,_BumpMap;
float4x4 _Vehicle;
struct Input { float2 uv_MainTex; float3 worldPos; };
void surf(Input i,inout SurfaceOutputStandard o){
 float2 uv=i.uv_MainTex;
 float3 base=tex2D(_MainTex,uv).rgb;
 float3 fine=tex2D(_MainTex,uv*3.0+.27).rgb;
 float macro=tex2D(_MainTex,i.worldPos.xz*.032).g;
 float lane=abs(frac((uv.x*4.33333-1.5)/5)*5-2.5);
 float track=1-smoothstep(.04,.47,abs(lane-.8));
 float2 p=abs(mul(_Vehicle,float4(i.worldPos,1)).xz);
 float under=(1-smoothstep(.52,1.24,p.x))*(1-smoothstep(1.73,2.72,p.y));
 float contact=1-smoothstep(.02,.37,length((p-float2(.799,1.426))*float2(1.3,1)));
 float shade=(1-.44*under)*(1-.7*contact);
 o.Albedo=(base*.68+fine*.32)*float3(.65,.67,.69)*(.9+.25*macro-.056*track)*shade;
 o.Occlusion=shade;
 float3 n=UnpackNormal(tex2D(_BumpMap,uv)),f=UnpackNormal(tex2D(_BumpMap,uv*3+.27));
 o.Normal=normalize(float3(n.xy*.32+f.xy*.23,1));
 o.Smoothness=.18+.085*track+.08*(1-fine.g);
}
ENDCG
}
Fallback "Standard"
}
