Shader "Coast/Swell" {
Properties {
 _Reflection("Reflected coast",2D)="gray"{}
 _Ripple("Ripple normal",2D)="bump"{}
}
SubShader {Tags {"RenderType"="Opaque" "Queue"="Geometry+40"}
Pass {
Tags {"LightMode"="ForwardBase"}
CGPROGRAM
#pragma target 3.0
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_fog
#include "UnityCG.cginc"
#include "CoastLight.cginc"
#include "Lighting.cginc"
#include "CoastNoise.cginc"
sampler2D _Reflection,_Ripple;
float4x4 _MirrorVP;
struct v2f{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float4 mirror:TEXCOORD1;UNITY_FOG_COORDS(2)};
v2f vert(appdata_base v){
 v2f o;float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
 o.mirror=mul(_MirrorVP,float4(p,1));
 p.y+=.092*(coastNoise(p.xz*.052+_Time.y*.12)-.5);
 o.world=p;o.pos=UnityWorldToClipPos(p);UNITY_TRANSFER_FOG(o,o.pos);return o;
}
float4 frag(v2f i):SV_Target{
 float2 p=i.world.xz;float t=_Time.y;
 float2 a=UnpackNormal(tex2D(_Ripple,p*float2(.044,.125)+t*float2(.009,.018))).xy;
 float2 b=UnpackNormal(tex2D(_Ripple,p.yx*.09-t*float2(.012,.006))).yx;
 float fade=1-smoothstep(18,135,length(i.world.xz-_WorldSpaceCameraPos.xz));
 float2 swell=float2(coastNoise(p*float2(.23,.83)+t*.19),coastNoise(p.yx*float2(.45,.12)-t*.13))-.5;
 // Crosswind ripples ride longer waves. Suppress subpixel crests at grazing angles.
 float2 wind=float2(.8,.6),crosswind=float2(-.6,.8);
 float2 q=float2(dot(p,wind),dot(p,crosswind));
 float2 waves=cos(float2(q.x*1.32-t*1.74,q.y*2.15+q.x*.63-t*2.41)+swell*1.8);
 float footprint=max(length(ddx(p)),length(ddy(p)));
 float resolve=1-smoothstep(.08,.85,footprint);
 float2 capillary=UnpackNormal(tex2D(_Ripple,q*float2(.74,.23)-t*float2(.067,.029))).xy;
 float2 slope=(a+b)*.19+swell*.135;
 slope+=wind*(waves.x*.047+capillary.x*.18)+crosswind*(waves.y*.028+capillary.y*.14);
 slope*=fade*(.25+.75*resolve);
 slope+=.008*waves*(1-smoothstep(42,180,length(p-_WorldSpaceCameraPos.xz)));
 float3 n=normalize(float3(slope.x,1,slope.y));
 float3 v=normalize(_WorldSpaceCameraPos-i.world);
 float fresnel=.065+.78*pow(1-saturate(dot(n,v)),5);
 float2 uv=i.mirror.xy/max(.001,i.mirror.w)*.5+.5;
 float2 edge=saturate(min(uv,1-uv)*12);
 float3 reflected=tex2D(_Reflection,clamp(uv+slope*float2(.072,.145),.002,.998)).rgb;
 float3 sky=lerp(float3(.51,.66,.75)*_CoastTint,reflected,edge.x*edge.y*step(.01,i.mirror.w));
 float2 coast=p-float2(310,0);
 float angle=atan2(coast.y,-coast.x);
 float distanceToShore=length(coast)-355+24*cos(3*angle)+12*cos(5*angle);
 // Use the same coastline as the road. Breakers follow the irregular rock shelf.
 float shoal=coastNoise(q*.073);
 float depth=max(0,distanceToShore+3.8*(shoal-.5));
 float lace=coastNoise(p*1.65+wind*t*.37+swell);
 float crest=sin(depth*2.35+t*1.95+lace*2.6);
 float foam=(1-smoothstep(1,8.5,depth))*smoothstep(.46,.83,lace+.23*crest+.15*waves.x)*resolve;
 float transmission=exp(-depth*.093);
 float3 water=lerp(float3(.036,.205,.275),float3(.10,.51,.48),transmission)*(.89+.21*shoal+.63*slope.y);
 float highlight=saturate(dot(reflect(-v,n),_CoastSun));
 float sun=.19*pow(highlight,28)+(.38+1.35*resolve)*pow(highlight,96+360*resolve);
 float3 col=lerp(water*_CoastTint,sky,fresnel)+_LightColor0.rgb*sun*.8;
 col=lerp(col,float3(.76,.86,.86)*_CoastTint,foam*.65);
 UNITY_APPLY_FOG(i.fogCoord,col);return float4(CoastGrade(col+CoastScatter(i.world-_WorldSpaceCameraPos)),1);
}
ENDCG
}
}
}
