Shader "Coast/Fleet paint" {
Properties {
 _MainTex("Factory finish",2D)="white"{}
 _MR("Metallic roughness",2D)="white"{}
 _Normal("Detail",2D)="bump"{}
 _Sky("Reflection",2D)="gray"{}
 _Tint("Pigment",Color)=(1,1,1,1)
 _Matte("Matte",Float)=0
 _Metallic("Metal flakes",Float)=1
 _Apply("Paint mix",Float)=1
 _Model("Vehicle",Float)=1
 _Brake("Stop lamps",Float)=0
 _Active("Driver",Float)=0
 _Rim("Wheel face",Float)=0
}
SubShader {
 Tags {"RenderType"="Opaque"}
 Cull Off
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows vertex:vert addshadow noforwardadd finalcolor:finish
 #pragma target 3.0
 #include "CoastLight.cginc"
 sampler2D _MainTex,_MR,_Normal,_Sky;
 float4 _Tint,_Sky_HDR;
 half _Model,_Apply,_Matte,_Metallic,_Rim,_Brake,_Active;
 struct Input {float2 uv_MainTex; float3 local; float3 worldPos; float3 worldRefl; float3 viewDir; INTERNAL_DATA};
 void vert(inout appdata_full v,out Input i){UNITY_INITIALIZE_OUTPUT(Input,i);i.local=v.vertex.xyz;}
 void finish(Input i,SurfaceOutputStandard o,inout fixed4 c){c.rgb=CoastGrade(c.rgb);}
 float band(float a,float l,float h){return step(l,a)*step(a,h);}
 float lineMask(float d,float halfWidth){return 1-smoothstep(halfWidth,halfWidth+.008,abs(d));}
 void surf(Input i,inout SurfaceOutputStandard o){
  float2 uv=i.uv_MainTex;
  half3 a=tex2D(_MainTex,uv).rgb;
  half3 mr=tex2D(_MR,uv).rgb;
  half3 n=UnpackNormal(tex2D(_Normal,uv));
  float Y=dot(a,float3(.29,.60,.11));
  o.Normal=n;o.Albedo=a;o.Metallic=mr.b;o.Smoothness=clamp(1-mr.g,.19,.87);
  if(_Rim>.5){
   o.Metallic=max(.43,mr.b);
   o.Smoothness=lerp(.32,.79,saturate(Y*1.7));o.Occlusion=.84;
   o.Emission=a*.048;return;
  }
  // Window meshes are physically cut. Use the same untransformed coordinates on
  // the door and the body. Keep the supplier's lamp lenses, brightwork and tyres.
  float x=abs(i.local.x),y=i.local.y,z=i.local.z;
  float tuc=1-step(1.5,_Model),buick=step(2.5,_Model),gen=1-tuc-buick;
  float sill=.45+.11*tuc-.035*buick;
  float trim=band(y,sill,1.14)*step(.795,x)*band(z,-2.04,1.99);
  float core=trim*band(z,-1.006,.944);
  float arch=step(.94,abs(z))*step(y,.93);
  float bonnet=step(1.06,y)*step(.86,z);
  float garnish=step(1.52,y)+step(.97,x);
  float maskT=smoothstep(.21,.29,Y)*(1-smoothstep(.74,.86,Y))*step(.466,y);
  float maskW=smoothstep(.46,.67,Y)*step(.404,y);
  float bright=lerp(maskW,maskT,tuc);
  float lowGlass=band(y,1.131,1.56)*band(z,-2.1,.86)*step(Y,.37);
  float mask=bright*(1-lowGlass);
  // Preserve high-contrast details on the fascia and the tailgate.
  float grille=gen*step(2.28,z)*step(x,.61)*band(y,.574,.955);
  float mirror=step(.959,x)*band(y,1.085,1.33)*smoothstep(.24,.49,Y);
  float plate=step(2.18,abs(z))*step(x,.304)*band(y,.39,.64);
  float badge=step(x,.123)*band(y,.82,1.055)*step(2.16,abs(z));
  float area=max(max(core,trim*(1-arch)),bonnet)*smoothstep(.153,.245,Y);
  float belt=step(.82,x)*band(y,1.10,1.17-.018*z)*band(z,-1.27,.81);
  area=max(area,belt*smoothstep(.125,.22,Y));
  mask=max(mask,max(mirror,area));
  mask=max(mask,bright*step(.5,garnish));
  // Model-specific lamps follow the swept profiles, including the two-line GV80 lenses.
  float ledT=lineMask(y-(.895+.026*x*x),.009)*step(x,.754);
  float ledG=max(lineMask(y-(.854+.065*x),.014),lineMask(y-(.735+.081*x),.012))*band(x,.59,.932);
  float ledB=max(lineMask(y-(.769+.164*x),.009),lineMask(y-(.857+.181*x),.009)*step(.61,x))*band(x,.45,.85);
  float led=step(2.02,z)*(tuc*ledT+gen*ledG+buick*ledB);
  float lamp=step(1.98,z)*step(.54,x)*band(y,.6,.957);
  float rear=step(z,-1.85)*band(y,.71,1.216);
  float red=rear*smoothstep(.043,.149,a.r-max(a.g,a.b));
  float tailT=max(lineMask(y-1.052,.009)*step(x,.743),lineMask(x-.781,.022)*band(y,.813,1.069));
  float tailG=max(lineMask(y-1.033,.012),lineMask(y-.923,.012))*band(x,.43,.906);
  float tailB=lineMask(y-(1.158-.092*x*x),.013)*step(x,.875);
  float light=max(red,step(z,-2.22)*(tuc*tailT+gen*tailG+buick*tailB));
  float reverse=step(z,-2.27)*lineMask(y-.651,.012)*band(x,.49,.694);
  float exclude=saturate(grille+plate+badge+light+led+lamp*(1-smoothstep(.43,.77,Y)));
  mask=saturate(mask)*_Apply*(1-exclude);
  // Suppress baked image lighting on smooth doors, retain low amplitude surface grain.
  float shade=lerp(.942+.067*Y,.984,core);
  o.Albedo=lerp(a,_Tint.rgb*shade,mask);
  o.Metallic=lerp(mr.b*.81,.29*_Metallic*(1-.57*_Matte),mask);
  o.Smoothness=lerp(o.Smoothness,.712-.304*_Matte,mask);
  o.Normal=normalize(float3(n.xy*(1-.976*mask),max(.12,n.z)));
  o.Occlusion=lerp(.62,1,smoothstep(.3,.84,y));
  float3 ray=normalize(WorldReflectionVector(i,o.Normal));
  float2 coords=float2(.5-atan2(ray.z,ray.x)*.15915494,1-acos(clamp(ray.y,-1,1))*.31830989);
  half4 sky=tex2Dlod(_Sky,float4(coords,0,2.9+4.1*(1-o.Smoothness)));
  half3 env=_Sky_HDR.x>0?DecodeHDR(sky,_Sky_HDR):sky.rgb;
  float edge=pow(1-saturate(abs(dot(normalize(i.viewDir),o.Normal))),5);
  o.Emission=mask*_CoastTint*min(env,2.1)*(.058+.049*o.Smoothness+.052*edge)*o.Occlusion;
  o.Emission+=light*lerp(half3(.16+.41*_Darkness,.004,.01),half3(1.38,.074,.034),_Brake);
  o.Emission+=half3(.85,.93,1)*(led*(.24+_Darkness*(.85+.51*_HighBeam*_Active))+_Active*_Reverse*reverse);
  // Back of the metal frame is lined in charcoal, not mirror-polished steel.
  float3 eye=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz;
  if(abs(eye.x)<.801 && abs(eye.z)<1.65 && eye.y<1.6 && y>1.12 && z<1.18){
   o.Metallic=.025;o.Smoothness=.25;o.Albedo=half3(.099,.108,.123);o.Emission*=.035;
  }
  float3 ds=_StreetPos-i.worldPos;
  o.Emission+=exp2(-dot(ds,ds)*.018)*_Darkness*half3(.95,.71,.45)*(.13+.74*o.Albedo);
 }
 ENDCG
}
Fallback "Standard"
}
