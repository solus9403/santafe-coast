Shader "City/Facade" {
 Properties{ _MainTex("Stone grain",2D)="white"{} }
 SubShader { Tags {"RenderType"="Opaque" "Queue"="Geometry+15"}
 Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "CoastLight.cginc"
 #include "CoastNoise.cginc"
 sampler2D _MainTex;
 struct O{float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 norm:TEXCOORD1;float4 info:TEXCOORD2;};
 O vert(appdata_full v){
  O o;o.pos=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
  o.norm=UnityObjectToWorldNormal(v.normal);o.info=v.texcoord;return o;
 }
 half4 frag(O i):SV_Target{
  float3 p=i.world;
  half3 n=i.norm;
  float style=i.info.z,seed=i.info.w;
  float3 delta=_WorldSpaceCameraPos-p;
  float dist=length(delta);
  float3 eye=delta/max(.01,dist);
  p.y=i.info.x;
  float2 uv=float2(dot(p.xz,float2(-n.z,n.x)),p.y);
  // Curtain wall, masonry, punched concrete or ribbon glass, plus shops below.
  float store=step(3.5,style)*(1-step(4.5,style));
  float brick=step(.5,style)*(1-step(1.5,style));
  float ribbon=step(2.5,style)*(1-step(3.5,style));
  float stone=step(1.5,style)*(1-step(2.5,style));
  float2 grid=uv/float2(1.45+.64*seed+.63*stone,3.35);
  grid.y=(p.y-4)/3.35;
  grid.y=lerp(grid.y,(p.y-.04)/3.18,store);
  float2 cell=frac(grid),edges=min(cell,1-cell);
  float2 aa=clamp(fwidth(grid)*.54,.002,.24);
  float2 frame=float2(.022+.116*brick+.12*stone,.047+.095*brick+.12*stone+.105*ribbon);
  float2 hole=smoothstep(frame-aa,frame+aa,edges);
  float pane=hole.x*hole.y*(1-abs(n.y))*(1-step(4.5,style));
  float occupied=coastHash(floor(grid)+seed*35);
  float sun=saturate(dot(n,_CoastSun));
  float grit=tex2D(_MainTex,uv*.16).r;
  half3 wall=lerp(half3(.33,.4,.45),half3(.79,.775,.69),saturate(seed*.67+stone*.46));
  wall=lerp(wall,lerp(half3(.46,.225,.147),half3(.6,.42,.32),seed),brick);
  // Staggered brick joints disappear before their pitch becomes subpixel.
  float2 brickGrid=uv*float2(3.6,10);
  brickGrid.x+=.5*frac(floor(brickGrid.y)*.5)*2;
  float joint=min(frac(brickGrid.x),frac(brickGrid.y));
  float mortar=brick*(1-smoothstep(.04,.1,joint))*(1-smoothstep(.12,.66,aa.y*32));
  wall=lerp(wall,half3(.705,.66,.602),mortar);
  float2 tile=uv/float2(1.44,1.115);
  float2 cuts=smoothstep(.474,.5,abs(frac(tile)-.5));
  float grout=max(cuts.x,cuts.y)*(1-smoothstep(.08,.38,aa.x));
  wall*=1-stone*.17*grout;
  wall=lerp(wall,half3(.46,.525,.553)*(.86+.28*seed),ribbon*.66);
  wall*=(.76+.47*grit)*(.57+.48*sun);
  float bevel=min(edges.x-frame.x,edges.y-frame.y);
  float trim=1-smoothstep(.006,.034+aa.x,abs(bevel));
  wall*=1-.41*trim;
  // Recessed sill, floor shadow, mullions and partial venetian blinds.
  float recess=smoothstep(.0,.083,min(cell.x-frame.x,1-cell.y-frame.y));
  float mullion=1-smoothstep(.01,.018+aa.x,abs(cell.x-.5));
  float horizon=smoothstep(-.13,.46,-eye.y+.1*occupied);
  float skyStrip=saturate(.35+.58*seed+.08*floor(frac(grid.x*.23)*3));
  half3 glass=lerp(half3(.056,.115,.154),half3(.44,.64,.75),horizon)*skyStrip;
  float reflection=1-saturate(dot(eye,n));
  glass+=half3(.14,.19,.22)*reflection*reflection;
  float blind=step(.52,occupied)*smoothstep(.98-occupied*.61,1-occupied*.61,cell.y);
  glass=lerp(glass,half3(.37,.41,.44),blind*.67);
  // Reflected skyline in the low-e glazing, with paired spandrels and recessed shop bays.
  float3 reflected=reflect(-eye,n);
  float tower=coastHash(floor(float2(reflected.x,reflected.z)*13)+seed);
  float skyline=1-smoothstep(.24*tower-.035,.24*tower+.035,reflected.y);
  glass*=1-.3*skyline*(1-blind);
  float slab=1-smoothstep(.14,.19,cell.y);
  glass=lerp(glass,half3(.105,.209,.232),slab*.67*(1-store));
  glass*=.75+.25*recess;
  glass+=half3(.046,.073,.075)*smoothstep(.56,.91,seed);
  glass*=1-store*.32*(1-smoothstep(.02,.055,abs(frac(uv.x*.34+eye.x*.21)-.5)));
  float floorSet=coastHash(float2(floor(grid.y*.333),seed));
  float3 tint=lerp(float3(.72,.91,1.07),float3(.58,.87,1.22),seed);
  glass=lerp(glass,glass*tint,saturate(1-style));
  glass*=.92+.12*floorSet;
  float floorLip=smoothstep(.16,.19,cell.y);
  float light=max(store*.8,step(.65,occupied)*(.65+.33*blind));
  half3 warm=lerp(half3(.99,.73,.41),half3(.7,.84,.94),frac(occupied*9.3));
  half3 c=lerp(wall,glass,pane)*_CoastTint;
  c+=warm*light*pane*(.055+.735*_Darkness)*lerp(.35,1,floorLip);
  c*=1-.46*mullion*pane*step(.5,style)*(1-smoothstep(.014,.09,aa.x));
  c*=.69+.31*smoothstep(0,1.3,p.y);
  float fog=1-exp(-dist*.00061);
  return half4(CoastGrade(lerp(c,unity_FogColor.rgb,fog)),1);
 }
 ENDCG
 }
 }
}
