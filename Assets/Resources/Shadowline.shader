Shader "Coast/Shadowline" {
Properties{
[HideInInspector] _FaceCull("Face culling",Float)=0
_Sky("HDR panorama",2D)="gray"{}
_MainTex("Albedo",2D)="white"{}
_MR("GLTF MR",2D)="white"{}
_Normal("Normal",2D)="bump"{}
_Tint("Paint",Color)=(.5,.5,.5,1)
_Brake("Brake",Float)=0
_Wheel("Wheel",Float)=0
_Apply("Paint strength",Float)=0
_Matte("Matte",Float)=0
}
SubShader {
Tags {"RenderType"="Opaque"}
Cull [_FaceCull]
CGPROGRAM
#pragma surface surf Standard fullforwardshadows vertex:vert addshadow noforwardadd finalcolor:finishCoast
#pragma multi_compile_local _ COAST_SOLID
#pragma target 3.0
#include "Windows.cginc"
sampler2D _MainTex,_MR,_Normal,_Sky;
float4 _Sky_HDR;float _ActiveTucson;
float4 _Tint;float _Apply,_Matte,_Wheel,_Brake;
struct Input {float2 uv_MainTex;float3 local;float visibility;float3 worldPos;float3 worldRefl;float3 viewDir;INTERNAL_DATA};
void vert(inout appdata_full v,out Input o){UNITY_INITIALIZE_OUTPUT(Input,o);o.local=v.vertex.xyz;o.visibility=v.color.a;}
#include "CoastLight.cginc"
void finishCoast(Input i, SurfaceOutputStandard o,inout fixed4 col){
 col.rgb=CoastGrade(col.rgb);
}
void surf(Input IN,inout SurfaceOutputStandard o){
float2 uv=IN.uv_MainTex;float3 a=tex2D(_MainTex,uv).rgb;float3 mr=tex2Dbias(_MR,float4(uv,0,.85)).rgb;
float3 p=IN.local;float x=abs(p.x),y=p.y,z=p.z;
#ifdef COAST_SOLID
float gap=-1;
#else
float gap=Pane(p);clip(_Wheel>.5?1:-gap);
#endif
float b=dot(a,float3(.3,.6,.1));
// The multiview body is sand metallic. Classify its broad pigment separately
// from baked glints and grain, keeping neutral bright lamps and red lenses.
float3 base=tex2Dbias(_MainTex,float4(uv,0,1.6)).rgb;
float lightness=dot(base,float3(.30,.60,.10));
float panel=smoothstep(.14,.235,lightness)*(1-smoothstep(.57,.71,lightness));
panel*=1-smoothstep(.105,.21,max(abs(base.r-base.g),abs(base.g-base.b)));
float side=step(.493,y)*step(y,1.222)*step(.785,x)*step(-2.47,z)*step(z,2.11);
float hood=step(1.045,y)*step(1.09,z)*step(y,1.36);
float tail=step(.615,y)*step(y,1.305)*step(z,-2.15);
float roof=step(1.63,y)*step(y,1.797);
float glassZone=smoothstep(1.25,1.31,y)*(1-smoothstep(1.59,1.68,y))*(1-smoothstep(.13,.255,b))*(1-_Wheel);
float mask=panel*saturate(side+hood+tail+roof+step(.998,x))*_Apply;
// Use the shared vehicle-space belt and sill, not baked lighting, for the door skin.
float flank=smoothstep(.812,.855,x)*(1-smoothstep(.954,.985,x));
flank*=smoothstep(.492,.525,y)*(1-smoothstep(1.169,1.19,y));
flank*=smoothstep(-2.24,-2.14,z)*(1-smoothstep(1.94,2.06,z));
// Preserve dark hardware and recessed seams without inheriting the source paint highlights.
float handle=smoothstep(1.056,1.082,y)*(1-smoothstep(1.148,1.166,y));
handle*=1-smoothstep(.13,.175,min(abs(z+.09),abs(z+1.08)));
float skin=flank*(1-_Wheel)*_Apply;
skin*=smoothstep(.045,.105,b)*(1-handle*(1-smoothstep(.15,.27,b)));
float arch=1-smoothstep(.54,.77,abs(abs(z)-1.426));
skin*=lerp(1,smoothstep(.10,.19,b),arch*(1-smoothstep(.75,.88,y)));
float rearBand=smoothstep(-1.86,-1.64,z)*(1-smoothstep(-1.0,-.88,z))*flank;
skin=max(skin,rearBand*smoothstep(.88,.96,y)*(1-handle)*_Apply*(1-_Wheel));
mask=max(mask,skin);
float lamp=step(z,-2.19)*step(.68,x)*step(.70,y)*step(y,1.26)*smoothstep(.057,.14,a.r-a.g);
mask*=1-lamp;
float3 tint=_Tint.rgb*clamp(.967+.085*lightness,.945,1.035);
o.Albedo=lerp(a,tint,mask);
o.Metallic=lerp(mr.b*.82,(.28+.065*mr.b)*(1-.57*_Matte),mask);
o.Smoothness=lerp(clamp(1-mr.g,.19,.91),saturate(.836-.39*_Matte-.058*mr.g),mask);
float shoulder=skin*(1-handle)*smoothstep(.83,.94,y)*(1-smoothstep(-.96,-.65,z));
o.Smoothness=lerp(o.Smoothness,.755-.32*_Matte,shoulder);
float rubber=_Wheel*(1-smoothstep(.12,.28,b));
o.Albedo=lerp(o.Albedo,a*float3(.66,.78,.89),glassZone);
o.Metallic=lerp(lerp(o.Metallic,.24,glassZone),.015,rubber);
o.Smoothness=lerp(lerp(o.Smoothness,.94,glassZone),.22,rubber);
float3 n=UnpackNormal(tex2D(_Normal,uv));
o.Normal=normalize(float3(n.xy*(1-.966*max(mask,glassZone)),max(.2,n.z)));
o.Occlusion=lerp(.47,1,lerp(IN.visibility,.97,shoulder*.82))*lerp(.71,1,smoothstep(.22,.82,y+_Wheel*.42));
o.Emission=_CoastTint*a*smoothstep(.78,.94,b)*.36*(1-mask);
o.Emission+=lamp*lerp(float3(.33+.48*_Darkness,.008,.012),float3(1.45,.14,.075),_Brake);
float forward=step(1.98,z)*(1-_Wheel);
float strip=(1-smoothstep(.012,.023,abs(y-.993)))*(1-smoothstep(.67,.72,x));
float pillar=(1-smoothstep(.026,.045,abs(x-.78)))*smoothstep(.717,.748,y)*(1-smoothstep(.984,1.01,y));
float lens=(1-smoothstep(.072,.108,abs(x-.613)))*(1-smoothstep(.026,.05,abs(y-.779)));
float led=forward*max(max(strip,pillar)*(.21+.79*_Darkness),lens*_Darkness*(1+.65*_HighBeam*(1-_ActiveTucson)));
o.Emission+=float3(.82,.93,1)*led;
float reverseLens=step(z,-2.42)*step(.4,x)*step(x,.68)*(1-smoothstep(.013,.022,abs(y-.575)));
o.Emission+=reverseLens*(1-_ActiveTucson)*_Reverse*float3(.92,.98,1);
float3 toLight=_StreetPos-IN.worldPos;
float street=exp2(-dot(toLight,toLight)*.017)*_Darkness;
o.Emission+=street*float3(1,.74,.49)*(.13+.84*o.Albedo)*saturate(.25+y*.44);
float3 ray=normalize(WorldReflectionVector(IN,o.Normal));
float2 sphere=float2(.5-atan2(ray.z,ray.x)*.15915494,1-acos(clamp(ray.y,-1,1))*.31830989);
half4 panorama=tex2Dlod(_Sky,float4(sphere,0,2.25+5*(1-o.Smoothness)));
float3 environment=_Sky_HDR.x>0?DecodeHDR(panorama,_Sky_HDR):panorama.rgb;
o.Emission+=_CoastTint*min(environment,2.5)*(.028+.103*o.Smoothness+.06*pow(1-saturate(abs(dot(normalize(IN.viewDir),o.Normal))),5))*mask*o.Occlusion;
if(_Wheel<.5){float seal=smoothstep(-.018,-.011,gap);o.Albedo=lerp(o.Albedo,float3(.022,.025,.029),seal);o.Metallic*=1-seal;o.Smoothness=lerp(o.Smoothness,.34,seal);o.Emission*=1-seal;}
}
ENDCG
}
Fallback "Standard"
}
