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
 void vert(inout appdata_full v,out Input i){UNITY_INITIALIZE_OUTPUT(Input,i);i.local=v.vertex.xyz;
  // Soften scanned ripples without moving the silhouette or separating the door seam.
  float3 p=i.local;
  if(_Rim>.5)return;
  // Evaluate a shared curvature field in car space, including cut vertices on the door.
  float X=abs(p.x),Z=abs(p.z);
  float flank=smoothstep(.745,.84,X)*smoothstep(.37,.57,p.y)*
    (1-smoothstep(1.105,1.207,p.y))*(1-smoothstep(1.71,2.18,Z));
  float fender=smoothstep(.9,1.23,Z)*(1-smoothstep(1.65,2.06,Z));
  float archY=p.y-.394,archZ=Z-1.41;
  float lip=1-smoothstep(.4,.56,length(float2(archY,archZ)));
  float shoulder=.24*smoothstep(.94,1.15,p.y)-.19*(1-smoothstep(.47,.67,p.y));
  float3 side=normalize(float3(sign(p.x),shoulder+.12*(p.y-.84)-lip*archY*.52,
    .052*p.z+sign(p.z)*(.52*smoothstep(1.59,2.11,Z)-lip*archZ*.51)));
  // Long, continuous character lines from the belt to the rear haunch.
  float gv=1-step(.35,abs(_Model-2));
  float ridge=p.y-(.879-.027*p.z);
  side.y+=.09*tanh(30*ridge)*exp(-abs(ridge)*8)+gv*.075*tanh((p.y-.56)*26);
  float3 N=normalize(lerp(v.normal,side,flank*(.99-.09*fender)));
  float top=smoothstep(.48,.92,N.y)*smoothstep(.975,1.12,p.y)*smoothstep(.8,1.24,p.z);
  N=normalize(lerp(N,normalize(float3(.17*p.x,1,.13+.27*smoothstep(1.55,2.21,p.z))),.86*top));
  float hatch=smoothstep(1.92,2.17,-p.z)*smoothstep(.3,.82,-N.z);
  N=normalize(lerp(N,normalize(float3(.29*p.x,.07+.3*smoothstep(1,1.33,p.y),-1)),.83*hatch));
  // The Tucson lamp carrier is a shallow continuous arc, independent of the scan's baked facets.
  float carrier=(1-step(1.5,_Model))*smoothstep(2.0,2.17,p.z)*smoothstep(.696,.762,p.y)
    *(1-smoothstep(.951,.998,p.y))*(1-smoothstep(.728,.815,X));
  N=normalize(lerp(N,normalize(float3(.345*p.x,.026+.08*(p.y-.85),1)),carrier));
  v.normal=N;v.tangent.xyz=normalize(v.tangent.xyz-N*dot(N,v.tangent.xyz)+float3(1e-6,0,0));}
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
  float ledT=max(lineMask(y-(.889+.018*x*x),.009)*step(x,.742),
    lineMask(x-(.778-.18*(y-.81)),.014)*band(y,.745,.958));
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
  // A continuous body-colour layer across baked shadows, handles and both UV islands.
  float flank=smoothstep(.775,.862,x)*(1-smoothstep(1.73,1.98,abs(z)));
  float axle=min(abs(z-1.43),abs(z+1.43));
  float lip=.39+sqrt(max(0,.236-axle*axle));
  float lower=max(sill+.013,lip-.035);
  float shoulder=1.151+.027*gen-.021*z;
  float panel=flank*smoothstep(lower-.047,lower+.026,y)*(1-smoothstep(shoulder,shoulder+.014,y));
  float hood=smoothstep(.94,1.16,z)*(1-smoothstep(1.98,2.23,z))*smoothstep(.988,1.07,y)*(1-smoothstep(1.17,1.29,y));
  // Tucson rear: preserve the light bar, bright script and Hyundai emblem independently of body luminance.
  float hatch=tuc*smoothstep(1.925,2.09,-z)*smoothstep(.655,.76,y)*(1-smoothstep(1.15,1.211,y));
  float lettering=band(y,.915,.984)*step(x,.384)*smoothstep(.51,.8,Y);
  float emblem=band(y,1.085,1.176)*step(x,.098)*smoothstep(.31,.66,Y);
  float strip=band(y,1.026,1.069)*step(x,.754);
  float apron=tuc*smoothstep(1.99,2.16,-z)*band(y,.426,.686)*smoothstep(.23,.5,Y);
  mask=max(mask,max(hatch,apron));
  exclude=lerp(exclude,saturate(light+red+lettering+emblem+strip+reverse),hatch);
  mask=max(mask,max(panel,hood));
  // The Tucson nose has a painted panel between its two running lamps.
  // Segment by body-space contours so that baked highlights do not turn into holes.
  float nose=tuc*smoothstep(1.78,2.095,z);
  float cheek=smoothstep(.762,.832,x)*smoothstep(.63,.84,y);
  float upper=smoothstep(.945-.019*x*x,.963-.019*x*x,y);
  float bridge=smoothstep(.715,.741,y)*(1-smoothstep(.916,.948,y))*(1-smoothstep(.702,.766,x));
  float chin=smoothstep(.368,.425,y)*(1-smoothstep(.557,.596,y))*smoothstep(.62,.77,x);
  float mark=(1-smoothstep(.94,1.04,length(float2(x/.092,(y-1.014)/.029))))*smoothstep(.42,.68,Y);
  float coat=max(max(upper,bridge),max(cheek,chin));
  mask=lerp(mask,coat,nose);
  exclude=lerp(exclude,saturate(led+mark+plate),nose);
  float rail=tuc*smoothstep(.775,.872,x)*(1-smoothstep(.804,.965,z))*smoothstep(-1.64,-1.39,z);
  float beltY=1.157-.021*z;
  float skin=rail*smoothstep(.57,.625,y)*(1-smoothstep(beltY-.012,beltY+.003,y))*smoothstep(lip-.055,lip+.022,y);
  float sail=tuc*smoothstep(.78,.846,x)*(1-smoothstep(.96,1.004,x))*band(z,.48,1.246)*smoothstep(1.026,1.068,y)*(1-smoothstep(1.126,1.153,y));
  mask=max(mask,max(skin,sail));
  mask=saturate(mask)*_Apply*(1-exclude);
  // Suppress baked image lighting on smooth doors, retain low amplitude surface grain.
  float shade=lerp(.966+.031*Y,.984,max(nose,max(panel,hatch)));
  o.Albedo=lerp(a,_Tint.rgb*shade,mask);
  // Narrow inset along each shut line, with a body-colour pull above the recess.
  float post=-.181-.015*gen-.001*buick;
  float shut=1-smoothstep(.0018,.0045+fwidth(z),abs(z-post));
  float pullZ=min(abs(z-post-.177),abs(z+1.012));
  float pullY=y-(1.018+.014*gen-.021*z);
  float pocket=1-smoothstep(.7,1.1,length(float2(pullZ/.115,pullY/.044)));
  float pull=1-smoothstep(.0,.005,length(float2(max(0,pullZ-.081),pullY-.003))-.013);
  float handle=saturate(panel*(1-smoothstep(.001,.007,abs(pullY)-.012))*(1-smoothstep(.076,.091,pullZ)));
  o.Albedo*=1-panel*(shut*.29+pocket*.105);
  o.Albedo=lerp(o.Albedo,lerp(_Tint.rgb*.58+.09,half3(.034,.036,.04),buick),handle*_Apply);
  o.Albedo+=panel*pull*(.013+.105*saturate(64*pullY));
  o.Metallic=lerp(mr.b*.81,.29*_Metallic*(1-.57*_Matte),mask);
  o.Smoothness=lerp(o.Smoothness,.635-.239*_Matte,mask);
  float clean=max(mask,nose*bridge);
  o.Normal=normalize(float3(n.xy*lerp(.52,.003,clean),lerp(max(.22,n.z),1,clean)));
  o.Occlusion=lerp(.62,1,smoothstep(.3,.84,y));
  float3 ray=normalize(WorldReflectionVector(i,o.Normal));
  float2 coords=float2(.5-atan2(ray.z,ray.x)*.15915494,1-acos(clamp(ray.y,-1,1))*.31830989);
  half4 sky=tex2Dlod(_Sky,float4(coords,0,3.75+4.1*(1-o.Smoothness)));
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
