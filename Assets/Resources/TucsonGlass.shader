Shader "City/Laminated" {
 SubShader {Tags{"Queue"="Transparent" "RenderType"="Transparent"}
 Pass {Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "CoastLight.cginc"
 struct O{float4 p:SV_POSITION;float3 v:TEXCOORD0;float3 n:TEXCOORD1;};
 O vert(appdata_base i){O o;o.p=UnityObjectToClipPos(i.vertex);o.v=WorldSpaceViewDir(i.vertex);o.n=UnityObjectToWorldNormal(i.normal);return o;}
 half4 frag(O i):SV_Target{
 float3 n=normalize(i.n),v=normalize(i.v);
 float f=pow(1-saturate(abs(dot(n,v))),3);
 float3 eye=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz;
 float cockpit=step(abs(eye.x),.83)*step(abs(eye.z),1.5);
 return half4(_CoastTint*lerp(half3(.055,.105,.13),half3(.5,.65,.74),saturate(reflect(-v,n).y+.12)),lerp(.235+.45*f,.047+.087*f,cockpit));
 }
 ENDCG
 }}
}
