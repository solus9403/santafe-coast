Shader "Coast/Shadowline" {
Properties{
_Sky("HDR panorama",2D)="gray"{}
_MainTex("Albedo",2D)="white"{}
_MR("GLTF MR",2D)="white"{}
_Normal("Normal",2D)="bump"{}
_Tint("Paint",Color)=(.5,.5,.5,1)
_Wheel("Wheel",Float)=0
_Apply("Paint strength",Float)=0
_Matte("Matte",Float)=0
}
SubShader {
Tags {"RenderType"="Opaque"}
Cull Off
CGPROGRAM
#pragma surface surf Standard fullforwardshadows vertex:vert addshadow
#pragma target 3.0
#include "Windows.cginc"
sampler2D _MainTex,_MR,_Normal,_Sky;
float4 _Sky_HDR;
float4 _Tint;float _Apply,_Matte,_Wheel;
struct Input {float2 uv_MainTex;float3 local;float visibility;float3 worldRefl;INTERNAL_DATA};
void vert(inout appdata_full v,out Input o){UNITY_INITIALIZE_OUTPUT(Input,o);o.local=v.vertex.xyz;o.visibility=v.color.a;}
void surf(Input IN,inout SurfaceOutputStandard o){
float2 uv=IN.uv_MainTex;float3 a=tex2D(_MainTex,uv).rgb;float3 mr=tex2D(_MR,uv).rgb;
float3 p=IN.local;float x=abs(p.x),y=p.y,z=p.z;
float gap=Pane(p);clip(_Wheel>.5?1:-gap);
float b=dot(a,float3(.3,.6,.1));
float panel=smoothstep(.14,.257,b)*(1-smoothstep(.355,.50,b));
panel*=1-smoothstep(.055,.13,abs(a.r-a.b));
float side=step(.50,y)*(1-step(1.265,y))*step(.785,x)*step(-2.46,z)*step(z,2.11);
float hood=step(1.045,y)*step(1.09,z)*step(y,1.36);
float tail=step(.64,y)*step(y,1.32)*step(z,-2.15);
float roof=step(1.644,y)*step(y,1.797);
float glassZone=smoothstep(1.25,1.31,y)*(1-smoothstep(1.59,1.68,y))*(1-smoothstep(.13,.255,b))*(1-_Wheel);
float mask=panel*saturate(side+hood+tail+roof+step(.998,x))*_Apply;
// Use the shared vehicle-space belt and sill, not baked lighting, for the door skin.
float flank=smoothstep(.812,.855,x)*(1-smoothstep(.938,.956,x));
flank*=smoothstep(.492,.525,y)*(1-smoothstep(1.169,1.19,y));
flank*=smoothstep(-1.53,-1.42,z)*(1-smoothstep(.92,1.02,z));
// Preserve dark hardware and recessed seams without inheriting the source paint highlights.
float handle=smoothstep(1.00,1.035,y)*(1-smoothstep(1.12,1.15,y));
handle*=1-smoothstep(.13,.175,min(abs(z+.09),abs(z+1.28)));
float skin=flank*(1-_Wheel)*_Apply;
skin*=smoothstep(.045,.105,b)*(1-handle*(1-smoothstep(.15,.27,b)));
mask=max(mask,skin);
float3 tint=_Tint.rgb*lerp(clamp((b+.03)/.345,.68,1.18),clamp(.92+.24*b,.94,1.06),skin);
o.Albedo=lerp(a,tint,mask);
o.Metallic=lerp(mr.b*.82,.31-.18*_Matte,mask);
o.Smoothness=lerp(clamp(1-mr.g,.19,.91),saturate(.91-.52*_Matte-.105*mr.g),mask);
float rubber=_Wheel*(1-smoothstep(.12,.28,b));
o.Albedo=lerp(o.Albedo,a*float3(.66,.78,.89),glassZone);
o.Metallic=lerp(lerp(o.Metallic,.24,glassZone),.015,rubber);
o.Smoothness=lerp(lerp(o.Smoothness,.94,glassZone),.22,rubber);
float3 n=UnpackNormal(tex2D(_Normal,uv));
o.Normal=normalize(float3(n.xy*(1-.61*max(mask,glassZone)),max(.2,n.z)));
o.Occlusion=lerp(.47,1,IN.visibility)*lerp(.71,1,smoothstep(.22,.82,y+_Wheel*.42));
o.Emission=a*smoothstep(.78,.94,b)*.36*(1-mask);
float3 ray=normalize(WorldReflectionVector(IN,o.Normal));
float2 sphere=float2(.5-atan2(ray.z,ray.x)*.15915494,1-acos(clamp(ray.y,-1,1))*.31830989);
half4 panorama=tex2Dlod(_Sky,float4(sphere,0,1.8+5*(1-o.Smoothness)));
float3 environment=_Sky_HDR.x>0?DecodeHDR(panorama,_Sky_HDR):panorama.rgb;
o.Emission+=min(environment,2.5)*(.04+.11*o.Smoothness)*mask*o.Occlusion;
if(_Wheel<.5){float seal=smoothstep(-.018,-.011,gap);o.Albedo=lerp(o.Albedo,float3(.022,.025,.029),seal);o.Metallic*=1-seal;o.Smoothness=lerp(o.Smoothness,.34,seal);o.Emission*=1-seal;}
}
ENDCG
}
Fallback "Standard"
}
