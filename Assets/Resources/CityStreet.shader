Shader "City/Street" {
 Properties {
  _MainTex("Mineral",2D)="white"{}
  _Grass("Leaves",2D)="white"{}
  _Signs("Sign lettering",2D)="white"{}
 }
 SubShader { Tags {"RenderType"="Opaque" "Queue"="Geometry+30"}
 Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "CoastLight.cginc"
 #include "CoastNoise.cginc"
 sampler2D _MainTex,_Signs,_Grass,_SongdoMap;
 struct O{float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 norm:TEXCOORD1;float4 info:TEXCOORD2;};
 O vert(appdata_full v){
  O o;o.pos=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
  o.norm=UnityObjectToWorldNormal(v.normal);o.info=v.texcoord;return o;
 }
 half4 frag(O i):SV_Target{
  float3 p=i.world;
  float2 uv=p.xz+p.y*.47;
  float kind=i.info.z;
  half3 n=i.norm;
  if(kind>39.5){
   // B1 epoxy floor and close-spaced fluorescent fixtures, independent of daylight.
   half3 paint=half3(.56,.57,.58);
   float2 d=abs(frac((p.xz+float2(1,2))/9)-.5);
   half light=.78+.26*saturate(1.3-2.25*dot(d,d));
   if(kind<40.5){
    float2 grid=abs(frac(p.xz/5.4)-.5);
    float joint=smoothstep(.496,.5,max(grid.x,grid.y));
    paint=half3(.61,.61,.59)*(.94+.11*tex2D(_MainTex,uv*.22).r-.16*joint);
    paint+=.13*pow(saturate(1-3*d.x),6)*saturate(1-1.6*d.y);
   }else if(kind<41.5)paint=half3(.34,.36,.37);
   else if(kind<42.5)return half4(1,1,.97,1);
   else if(kind<43.5)paint=half3(.85,.85,.81);
   else if(kind<44.5)paint=half3(.96,.45,.08);
   else if(kind<45.5)paint=half3(.53,.29,.65);
   else if(kind<46.5)paint=half3(.08,.44,.71);
   else if(kind<47.5)paint=half3(.57,.72,.12);
   else if(kind<48.5)paint=half3(.1,.13,.14);
   else if(kind<49.5)paint=half3(1,.73,.12);
   else if(kind<50.5)paint=half3(.99,.99,.97);
   else paint=half3(.76,.77,.75);
   return half4(paint*light*(.84+.16*abs(n.y)+.07*n.x),1);
  }
  float sun=saturate(dot(n,_CoastSun));
  half3 grain=tex2D(_MainTex,uv*.51).rgb;
  half3 base=half3(.54,.535,.51)*(.68+.67*grain);
  if(kind<.5){
   // Running-bond paving with individually toned slabs and antialiased joints.
   float2 tile=p.xz*float2(1.22,2.44);
   float2 footprint=fwidth(tile);
   tile.x+=frac(floor(tile.y)*.5);
   float2 d=abs(frac(tile)-.5);
   float2 grout=smoothstep(.473-min(.13,footprint*.4),.5,d);
   float fade=1-smoothstep(.12,.45,max(footprint.x,footprint.y));
   base*=1+fade*(.17*(coastHash(floor(tile))-.5)-.45*max(grout.x,grout.y));
  }else if(kind<1.5){
   base*=1.21;
  }else if(kind<2.5){
   base=half3(.115,.15,.17)+.12*grain;
  }else if(kind<3.5){
   base=half3(.48,.263,.134)*(.6+.76*grain);
  }else if(kind<4.5){
   base=half3(.115,.105,.089)*(.72+.27*step(.5,frac(p.x*14)));
  }else if(kind<5.5){
   base=tex2D(_Grass,uv*.35).rgb*half3(.62,.87,.41)*(.79+.36*tex2D(_MainTex,uv*.033).g);
  }else if(kind<6.5){
   float2 ridges=frac(uv*15)-.5;
   base=half3(.825,.61,.148)*(.8+.32*smoothstep(.04,.14,dot(ridges,ridges)));
  }else if(kind<7.5){
   base=half3(.1,.212,.24);
  }
  if(kind>8.5&&kind<10.5)base=lerp(half3(.91,.93,.88),half3(.99,.68,.105),step(9.5,kind))*(.77+.36*grain);
  if(kind>10.5&&kind<11.5){
   // Two wind-driven ripple scales and the grazing-angle sky reflection.
   float2 flow=float2(.023,.014)*_Time.y;
   float ripple=tex2D(_MainTex,uv*float2(.38,1.24)+flow).r+tex2D(_MainTex,uv*float2(.62,.37)-flow.yx).g-1;
   float3 eye=normalize(_WorldSpaceCameraPos-p);
   float wave=tex2D(_MainTex,uv*.085-flow*.41).r-.5;
   ripple+=.34*wave;
   float reflection=pow(1-saturate(eye.y+.09*wave),4);
   base=lerp(half3(.026,.147,.172),half3(.54,.72,.83),saturate(reflection+.33*ripple));
   base+=half3(.86,.84,.67)*pow(saturate(dot(reflect(-_CoastSun,normalize(float3(.22*ripple,1,.17*ripple))),eye)),80);
  }else if(kind>12.5){
   base=lerp(half3(.96,.9,.76),half3(.98,.28,.043),step(.5,frac((p.x-p.z)*1.5+p.y)));
  }else if(kind>11.5){
   float seam=smoothstep(.95,.995,frac((p.x+p.z*.63+p.y*.28)*.76));
   base=half3(.74,.78,.81)*(.86+.25*grain-.15*seam);
  }
  half3 c=base*_CoastTint*(.59+.48*sun);
  float spill=tex2D(_SongdoMap,(p.xz+float2(1600,3000))/float2(2560,4800)).g;
  c+=base*half3(.93,.61,.335)*_Darkness*spill;
  if(kind>7.5&&kind<8.5){
   float2 atlas=float2(.005+.99*i.info.x,(i.info.w+.017+.966*i.info.y)*.015625);
   c=tex2D(_Signs,atlas).rgb*(.94+.1*sun-.11*_Darkness);
  }
  if(kind>13.5 && kind<14.5){
   float phase=fmod(_Time.y+20*i.info.w,40);
   float lens=floor(i.info.x*4);
   float lit=1-step(.5,abs(lens-(phase<16?3:(phase<19?1:0))));
   float2 pt=float2(frac(i.info.x*4),(i.info.y-.5)*1.38+.5)-.5;
   half3 bulb=lens<.5?half3(1,.038,.009):(lens<1.5?half3(1,.53,.008):half3(.01,1,.37));
   float radius=length(pt);
   float mask=1-smoothstep(.337,.355,radius);
   if(lens==2){
    lit=step(10,phase)*(1-step(16,phase));
    float arrow=min(max(abs(pt.y)-.056,abs(pt.x)-.24),max(abs(abs(pt.y)-(pt.x+.23))-.064,pt.x+.045));
    mask*=1-smoothstep(-.018,.018,arrow);
   }
   float rim=smoothstep(.354,.374,radius)*(1-smoothstep(.39,.414,radius));
   float dots=1-smoothstep(.24,.48,length(frac(pt*17)-.5));
   dots=lerp(dots,.6,saturate(fwidth(pt.x)*22));
   float glint=1-smoothstep(.04,.23,length(pt-float2(-.09,.18)));
   c=half3(.023,.028,.032)+rim*(.1+.09*pt.y)+glint*.13;
   c+=bulb*(mask*(.041+lit*(.8+1.2*dots))+.105*lit*exp(-9*radius*radius));
  }else if(kind>14.5 && kind<15.5){
   float planks=frac((p.x+p.z*.53)*5.6);
   c=half3(.58,.419,.29)*(.73+.5*grain)*(.71+.29*smoothstep(.02,.084,planks))*_CoastTint;
  }else if(kind>15.5){
   c=half3(.125,.156,.19)*(.92+.18*cos(21*(p.x+p.z))+.32*grain)*_CoastTint;
  }
  if(kind>17.5){
   float2 face=float2(dot(p.xz,float2(n.z,-n.x)),p.y);
   float seam=1-smoothstep(.026,.056,abs(frac(face.x*3.6)-.5));
   if(kind<18.5){
    float grille=step(.54,frac(face.y*4.5))*step(.5,frac(face.x*3.6));
    c=half3(.44,.246,.144)*(.82+.26*grain-.36*seam-.37*grille)*_CoastTint;
   }
   else if(kind<19.5)c=half3(.95,.77,.47)*(.64+.53*_Darkness);
   else if(kind<20.5){
    float rib=1-smoothstep(.028,.096,abs(frac(p.y*1.34)-.5));
    float fine=1-smoothstep(.013,.04,abs(frac((p.z+p.x*.2)*.37)-.5));
    c=half3(.78,.81,.84)*(.78+.18*grain-.21*rib-.08*fine+.15*sun)*_CoastTint;
   }else if(kind<22.5){
    float3 eye=normalize(_WorldSpaceCameraPos-p);
    float fres=pow(1-abs(dot(eye,n)),3);
    half lit=step(.83,frac(floor(p.z*.44)*.719));
    c=lerp(half3(.034,.098,.11),half3(.34,.48,.52),saturate(.14+fres+p.y*.012+grain.g*.08))*_CoastTint;
    float3 ray=reflect(-eye,n);
    float col=floor(ray.z*9);
    float horizon=.12+.39*frac(col*.618+.41);
    half shadow=1-smoothstep(horizon-.012,horizon+.012,ray.y);
    half bar=step(.88,frac(ray.y*48))*shadow;
    c=lerp(c,half3(.49,.63,.74)*_CoastTint,.22*(1-shadow));
    c*=.97-.31*shadow+.17*bar;
    if(kind>21.5)c*=.54;
    c+=half3(.73,.49,.23)*_Darkness*(.09+.22*lit);
   }else if(kind<23.5){
    half leaves=tex2D(_Grass,(p.xz+p.y*float2(.34,.86))*.92).g;
    c=half3(.28,.43,.103)*(.45+leaves*.94)*(.73+.28*sun)*_CoastTint;
   }else if(kind>30.5){
    float2 panel=face/float2(2.45,1.08);
    float2 seam=abs(frac(panel)-.5);
    float joint=max(smoothstep(.485,.5,seam.x),smoothstep(.475,.5,seam.y));
    half3 paint=kind<31.5?half3(.89,.857,.788):kind<32.5?half3(.25,.288,.331):half3(.58,.631,.673);
    float rib=kind>31.5&&kind<32.5?.16*cos(face.x*28)*(1-smoothstep(.04,.24,fwidth(face.x))):0;
    c=paint*(.81+.22*grain-.18*joint+rib)*(.69+.37*sun)*_CoastTint;
   }else if(kind>27.5){
    float3 v=normalize(_WorldSpaceCameraPos-p);
    float3 sky=reflect(-v,n);
    float sheen=saturate(.47+.48*sky.y+.2*sun);
    if(kind<28.5){
     float2 panel=float2(face.x*.55+floor(p.y*.93)*.38,p.y*.93);
     float2 seamDist=abs(frac(panel)-.5);
     float2 mask=smoothstep(.46-fwidth(panel)*.5,.49+fwidth(panel)*.5,seamDist);
     half3 metal=lerp(half3(.29,.32,.34),half3(.86,.87,.83),sheen);
     c=metal*(.88+.12*grain-.21*max(mask.x,mask.y))*_CoastTint;
     c*=.78+.22*smoothstep(3,7,p.y);
     c+=half3(.22,.29,.46)*_Darkness*saturate(-n.y);
    }else{
     float bay=frac(face.x*.74);
     float frame=1-smoothstep(.014,.044,abs(bay-.5));
     float tint=step(.53,frac(floor(face.x*.74)*.632+floor(p.y*.226)*.137));
     c=lerp(half3(.075,.124,.173),half3(.48,.65,.74),sheen)*(.88+.12*tint);
     if(kind>29.5)c+=half3(.11,.138,.134);
     c=c*(1-.5*frame)*_CoastTint+half3(.91,.8,.54)*tint*.7*_Darkness;
    }
   }else if(kind>26.5){
    half leaf=tex2D(_Grass,(p.xz+p.y*.62)*1.69).g;
    c=lerp(half3(.135,.274,.074),half3(.92,.19,.45),smoothstep(.34,.53,leaf))*(.68+.35*sun)*_CoastTint;
   }else if(kind>24.5)c=(kind<25.5?half3(.61,.055,.07):half3(.07,.25,.61))*_CoastTint;
   else c=half3(.86,.48,.61)*(.81+.19*grain)*_CoastTint;
  }
  if(i.info.w>98.5){
   half4 region=tex2D(_SongdoMap,(p.xz+float2(1600,3000))/float2(2560,4800));
   half3 lawn=half3(.25,.409,.155)*(.65+.65*tex2D(_Grass,p.xz*.064).g);
   half3 under=lerp(c,lawn*_CoastTint,region.a);
   under=lerp(under,half3(.066,.238,.28)*_CoastTint,region.b);
   c=lerp(under,half3(.227,.249,.262)*_CoastTint,region.r);
  }
  if(kind>16.5 && kind<17.5){
   clip(length(_WorldSpaceCameraPos-p)-186);
   float2 uvLeaf=i.info.xy-.5;
   clip(.242-dot(uvLeaf,uvLeaf));
   c=half3(.135,.29,.105)*(.79+.48*i.info.y+.23*grain.g)*_CoastTint;
  }
  float fog=1-exp(-length(_WorldSpaceCameraPos-p)*.00072);
  return half4(CoastGrade(lerp(c,unity_FogColor.rgb,fog)),1);
 }
 ENDCG
 }
 }
}
