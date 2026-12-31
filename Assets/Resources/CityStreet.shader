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
   base=tex2D(_Grass,uv*.35).rgb*half3(.54,.83,.38);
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
   float reflection=pow(1-saturate(eye.y),4);
   base=lerp(half3(.054,.27,.315),half3(.54,.72,.83),saturate(reflection+.33*ripple));
   base+=half3(.86,.84,.67)*pow(saturate(dot(reflect(-_CoastSun,normalize(float3(.22*ripple,1,.17*ripple))),eye)),80);
  }else if(kind>12.5){
   base=lerp(half3(.96,.9,.76),half3(.98,.28,.043),step(.5,frac((p.x-p.z)*1.5+p.y)));
  }else if(kind>11.5){
   float seam=smoothstep(.95,.995,frac((p.x+p.z*.63+p.y*.28)*.76));
   base=half3(.74,.78,.81)*(.86+.25*grain-.15*seam);
  }
  half3 c=base*_CoastTint*(.59+.48*sun);
  float spill=tex2D(_SongdoMap,(p.xz+float2(1000,800))/2400).g;
  c+=base*half3(.93,.61,.335)*_Darkness*spill;
  if(kind>7.5&&kind<8.5){
   float2 atlas=float2(.005+.99*i.info.x,(i.info.w+.017+.966*i.info.y)*.0625);
   c=tex2D(_Signs,atlas).rgb*(.94+.1*sun-.11*_Darkness);
  }
  float fog=1-exp(-length(_WorldSpaceCameraPos-p)*.0025);
  return half4(CoastGrade(lerp(c,unity_FogColor.rgb,fog)),1);
 }
 ENDCG
 }
 }
}
