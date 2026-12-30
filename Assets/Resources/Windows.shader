Shader "Coast/Windows" {
SubShader{
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Pass{
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "Windows.cginc"
 struct O{float4 pos:SV_POSITION;float3 local:TEXCOORD0;float3 n:TEXCOORD1;float3 dir:TEXCOORD2;};
 O vert(appdata_base v){O o;o.pos=UnityObjectToClipPos(v.vertex);o.local=v.vertex.xyz;o.n=UnityObjectToWorldNormal(v.normal);o.dir=WorldSpaceViewDir(v.vertex);return o;}
 float4 frag(O i):SV_Target{
 float gap=Pane(i.local);clip(gap);
 float3 p=i.local;float3 axis=abs(p.x)>.695-.15*(p.y-1.22)&&p.z<.855-1.38*(p.y-1.22)&&p.z> -2.26+.38*(p.y-1.22)?float3(sign(p.x),.38,-.034*p.z):(p.z>0?float3(.29*p.x,1.38,1):float3(.22*p.x,.28,-1));
 float3 n=UnityObjectToWorldNormal(normalize(axis)),v=normalize(i.dir);
 float f=pow(1-saturate(abs(dot(n,v))),3);
 float sky=saturate(reflect(-v,n).y+.29);
 float edge=1-smoothstep(.002,.009+fwidth(p.x)*.25,gap);
 return lerp(float4(lerp(float3(.045,.09,.13),float3(.46,.62,.73),sky),.18+.42*f),float4(.022,.024,.03,.96),edge);
 }
 ENDCG
 }
}
}
