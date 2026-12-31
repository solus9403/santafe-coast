Shader "Coast/Lamp" {
 Properties{_MainTex("Display",2D)="white"{} _EmissionColor("Light",Color)=(1,0,0,1)}
 SubShader{Tags{"RenderType"="Opaque"} Cull Off
 Pass{CGPROGRAM
 #pragma vertex vert
 #pragma multi_compile_local _ CITY_MAP
 float3 _MapPose;
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;float4 _EmissionColor;
 struct O{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;}; O vert(float4 p:POSITION,float2 uv:TEXCOORD0){O o;o.pos=UnityObjectToClipPos(p);o.uv=uv;return o;}
 float4 frag(O i):SV_Target{
 #ifdef CITY_MAP
 float2 p=i.uv-.5;
 p.x*=1.64;
 float2 m=p*248+_MapPose.xz-float2(0,40);
 float2 q=abs(m-96*round(m/96));
 float road=1-smoothstep(5,6.5,min(q.x,q.y));
 float3 col=lerp(float3(.045,.11,.15),float3(.26,.37,.44),road);
 float2 bay=abs(m+float2(2.4,40));
 col=lerp(col,float3(.95,.65,.31),1-smoothstep(6,8,length(bay)));
 float2 dir=float2(sin(_MapPose.y),cos(_MapPose.y));
 float2 icon=float2(dot(p,dir.yx*float2(1,-1)),dot(p,dir));
 if(icon.y>-.046&&icon.y<.078&&abs(icon.x)<(.08-icon.y)*.44)col=float3(.22,.95,.82);
 return float4(col,1);
 #else
 return float4(_EmissionColor.rgb*tex2D(_MainTex,i.uv).rgb,1);
 #endif
 }
 ENDCG
 }}
}
