Shader "Coast/Ridge" {
Properties{ _MainTex("Cliffs",2D)="white"{} }
SubShader{Tags {"RenderType"="Opaque"}
Pass{
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
#include "CoastLight.cginc"
struct v2f{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 norm:TEXCOORD1;};
v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.world=v.vertex.xyz;o.norm=v.normal;return o;}
sampler2D _MainTex;
fixed4 frag(v2f i):SV_Target {
 float3 n=normalize(i.norm);float2 uv=float2(i.world.x+i.world.z*.38,i.world.y+i.world.z*.7)*.06;
 float lum=tex2D(_MainTex,uv).g;
 float3 stone=lerp(float3(.19,.24,.28),float3(.16,.255,.214),saturate(n.y*1.9-.5));
 stone*=_CoastTint;
 stone*=.65+.45*saturate(dot(n,_CoastSun))+.28*lum;
 float haze=1-exp(-.0025*length(i.world-_WorldSpaceCameraPos));
 return float4(CoastGrade(lerp(stone,float3(.71,.79,.87)*_CoastTint,haze)+CoastScatter(i.world-_WorldSpaceCameraPos)),1);
}
ENDCG
}}}
